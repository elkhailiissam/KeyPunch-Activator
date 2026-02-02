const express = require('express');
const crypto = require('crypto');

const router = express.Router();
const Key = require('../models/Key');
const Usage = require('../models/Usage');
const Delivery = require('../models/Delivery');
const authenticateApiKey = require('../middleware/auth');
const { decryptRequest, encryptResponse } = require('../middleware/decrypt');

const DELIVERY_TIMEOUT_MS = parseInt(process.env.DELIVERY_TIMEOUT_MS || 2 * 60 * 1000, 10);
const NON_REPORTED_BAN_THRESHOLD = parseInt(process.env.NON_REPORTED_BAN_THRESHOLD || 40, 10);

const sendEncrypted = (res, payload, apiKeyPlain, status = 200) => {
  try {
    const encrypted = encryptResponse(payload, apiKeyPlain);
    res.setHeader('Content-Type', 'text/plain; charset=utf-8');
    res.status(status).send(encrypted);
  } catch (error) {
    console.error('Encryption error:', error);
    res.status(500).json({ error: 'Failed to encrypt response' });
  }
};

router.get('/', authenticateApiKey, (req, res) => {
  res.status(410).json({ error: 'Legacy endpoint removed. Use /api/keys/encrypted for bulk keys or /api/keys/next/encrypted for single key.' });
});

router.post('/encrypted', authenticateApiKey, decryptRequest, async (req, res) => {
  try {
    const keys = await Key.find({ status: 'active' })
      .select('key -_id')
      .sort({ createdAt: -1 })
      .limit(1000);

    const keyList = keys.map(k => k.key);
    
    const response = {
      success: true,
      count: keyList.length,
      keys: keyList
    };

    const apiKey = req.headers['x-api-key'];
    sendEncrypted(res, response, apiKey);
  } catch (error) {
    console.error('Error fetching keys:', error);
    const errorResponse = { success: false, error: 'Failed to fetch keys' };
    const apiKey = req.headers['x-api-key'];
    sendEncrypted(res, errorResponse, apiKey, 500);
  }
});

router.post('/next/encrypted', authenticateApiKey, async (req, res) => {
  const apiKeyPlain = req.headers['x-api-key'];
  if (!apiKeyPlain) {
    return res.status(400).json({ error: 'X-API-Key header required' });
  }

  try {
    const apiKeyDoc = req.apiKey;
    const now = new Date();

    if (!apiKeyDoc.isActive) {
      return sendEncrypted(res, {
        success: false,
        error: 'API key has been banned due to excessive non-reported requests',
        code: 'BANNED',
      }, apiKeyPlain, 403);
    }

    if (apiKeyDoc.credits <= 0) {
      return sendEncrypted(res, {
        success: false,
        error: 'No credits remaining',
        code: 'NO_CREDITS',
      }, apiKeyPlain, 402);
    }

    const pending = await Delivery.findOne({ apiKeyId: apiKeyDoc._id, status: 'pending' }).sort({ issuedAt: -1 });
    if (pending) {
      if (pending.expiresAt <= now) {
        pending.status = 'expired';
        pending.resolvedAt = now;
        await pending.save();
        
        apiKeyDoc.nonReportedRequests = (apiKeyDoc.nonReportedRequests || 0) + 1;
        
        if (apiKeyDoc.nonReportedRequests >= NON_REPORTED_BAN_THRESHOLD) {
          apiKeyDoc.isActive = false;
          await apiKeyDoc.save();
          return sendEncrypted(res, {
            success: false,
            error: 'API key has been banned due to excessive non-reported requests',
            code: 'BANNED',
          }, apiKeyPlain, 403);
        }
        
        await apiKeyDoc.save();
      } else {
        return sendEncrypted(res, {
          success: false,
          error: 'Previous key still awaiting result',
          code: 'PENDING_DELIVERY',
          deliveryToken: pending.token,
        }, apiKeyPlain, 409);
      }
    }

    const keyDoc = await Key.findOne({ status: 'active' }).sort({ usedCount: 1, createdAt: 1 });
    if (!keyDoc) {
      return sendEncrypted(res, {
        success: false,
        error: 'No active keys available',
        code: 'NO_KEYS',
      }, apiKeyPlain, 404);
    }

    const token = crypto.randomBytes(32).toString('hex');
    const expiresAt = new Date(now.getTime() + DELIVERY_TIMEOUT_MS);
    const fingerprint = req.body?.fingerprint || null;

    await Delivery.create({
      apiKeyId: apiKeyDoc._id,
      keyId: keyDoc._id,
      keyValue: keyDoc.key,
      token,
      status: 'pending',
      expiresAt,
      ipAddress: req.ip,
      userAgent: req.get('user-agent'),
      deviceFingerprint: fingerprint,
    });

    await Usage.create({
      apiKeyId: apiKeyDoc._id,
      keyAttempted: keyDoc.key,
      success: false,
      deliveryToken: token,
      ipAddress: req.ip,
      userAgent: req.get('user-agent'),
    });

    keyDoc.usedCount += 1;
    keyDoc.lastUsed = now;
    await keyDoc.save();

    return sendEncrypted(res, {
      success: true,
      key: keyDoc.key,
      deliveryToken: token,
      creditsRemaining: apiKeyDoc.credits,
      expiresAt: expiresAt.toISOString(),
    }, apiKeyPlain);
  } catch (error) {
    console.error('Error issuing next key:', error);
    return sendEncrypted(res, {
      success: false,
      error: 'Failed to issue key',
      code: 'SERVER_ERROR',
    }, req.headers['x-api-key'], 500);
  }
});

router.post('/report/encrypted', authenticateApiKey, decryptRequest, async (req, res) => {
  const apiKeyPlain = req.headers['x-api-key'];
  const { key, success, deliveryToken, errorCode, errorMessage } = req.decryptedBody || {};

  if (deliveryToken) {
    try {
      const delivery = await Delivery.findOne({ token: deliveryToken, apiKeyId: req.apiKey._id });
      if (!delivery) {
        return sendEncrypted(res, {
          success: false,
          error: 'Unknown delivery token',
          code: 'TOKEN_NOT_FOUND',
        }, apiKeyPlain, 404);
      }

      if (delivery.status !== 'pending') {
        return sendEncrypted(res, {
          success: true,
          message: 'Delivery already resolved',
          creditsRemaining: req.apiKey.credits,
        }, apiKeyPlain);
      }

      const matchesKey = !key || key === delivery.keyValue;
      if (!matchesKey) {
        console.warn(`Delivery token/key mismatch for apiKey ${req.apiKey._id}`);
      }

      delivery.status = success ? 'success' : 'failed';
      delivery.resolvedAt = new Date();
      delivery.errorCode = errorCode || null;
      delivery.errorMessage = errorMessage || null;
      await delivery.save();

      await Usage.findOneAndUpdate(
        { deliveryToken },
        {
          success: !!success,
          errorCode: errorCode || null,
          errorMessage: errorMessage || null,
          resultAt: new Date(),
        },
        { sort: { createdAt: -1 } }
      );

      const keyUpdate = {
        lastUsed: new Date(),
      };
      if (success) {
        keyUpdate.status = 'used';
        keyUpdate.lastErrorCode = null;
        keyUpdate.lastErrorMessage = null;
      } else {
        keyUpdate.status = 'failed';
        keyUpdate.lastErrorCode = errorCode || null;
        keyUpdate.lastErrorMessage = errorMessage || null;
      }
      await Key.updateOne({ _id: delivery.keyId }, keyUpdate);

      const wasExpired = delivery.status === 'expired' || (delivery.expiresAt && delivery.expiresAt <= new Date());
      
      if (success) {
        req.apiKey.credits = Math.max(0, (req.apiKey.credits || 0) - 1);
      }
      
      if (wasExpired) {
        req.apiKey.nonReportedRequests = Math.max(0, (req.apiKey.nonReportedRequests || 0) - 1);
      }

      await req.apiKey.save();

      return sendEncrypted(res, {
        success: true,
        creditsRemaining: req.apiKey.credits,
        status: success ? 'success' : 'failed',
      }, apiKeyPlain);
    } catch (error) {
      console.error('Error reporting usage:', error);
      return sendEncrypted(res, {
        success: false,
        error: 'Failed to report usage',
        code: 'SERVER_ERROR',
      }, apiKeyPlain, 500);
    }
  }

  if (!key) {
    return sendEncrypted(res, {
      success: false,
      error: 'Key is required',
      code: 'MISSING_KEY',
    }, apiKeyPlain, 400);
  }

  try {
    const keyDoc = await Key.findOne({ key });
    if (keyDoc) {
      if (success) {
        keyDoc.status = 'used';
      }
      await keyDoc.save();
    }

    await Usage.findOneAndUpdate(
      { keyAttempted: key, apiKeyId: req.apiKey._id },
      { success: success || false },
      { sort: { createdAt: -1 } }
    );
    return sendEncrypted(res, {
      success: true,
      message: 'Usage reported',
    }, apiKeyPlain);
  } catch (error) {
    console.error('Error reporting usage:', error);
    return sendEncrypted(res, {
      success: false,
      error: 'Failed to report usage',
      code: 'SERVER_ERROR',
    }, apiKeyPlain, 500);
  }
});

router.post('/report', authenticateApiKey, (req, res) => {
  res.status(410).json({ error: 'Legacy endpoint removed. Use /api/keys/report/encrypted.' });
});

router.post('/add/encrypted', authenticateApiKey, decryptRequest, async (req, res) => {
  try {
    const { keys } = req.decryptedBody;

    if (!Array.isArray(keys) || keys.length === 0) {
      const errorResponse = { success: false, error: 'Keys array is required' };
      const apiKey = req.headers['x-api-key'];
      return sendEncrypted(res, errorResponse, apiKey, 400);
    }

    const results = { added: 0, skipped: 0, errors: [] };

    for (const keyStr of keys) {
      try {
        const trimmedKey = keyStr.trim().toUpperCase();
        if (!/^[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}$/.test(trimmedKey)) {
          results.errors.push({ key: trimmedKey, error: 'Invalid format' });
          results.skipped++;
          continue;
        }

        const existing = await Key.findOne({ key: trimmedKey });
        if (existing) {
          results.skipped++;
          continue;
        }

        await Key.create({ key: trimmedKey, status: 'active' });
        results.added++;
      } catch (error) {
        results.errors.push({ key: keyStr, error: error.message });
        results.skipped++;
      }
    }

    const response = { success: true, results };
    const apiKey = req.headers['x-api-key'];
    sendEncrypted(res, response, apiKey);
  } catch (error) {
    console.error('Error adding keys:', error);
    const errorResponse = { success: false, error: 'Failed to add keys' };
    const apiKey = req.headers['x-api-key'];
    sendEncrypted(res, errorResponse, apiKey, 500);
  }
});

router.post('/add', authenticateApiKey, async (req, res) => {
  try {
    const { keys } = req.body;

    if (!Array.isArray(keys) || keys.length === 0) {
      return res.status(400).json({ error: 'Keys array is required' });
    }

    const results = { added: 0, skipped: 0, errors: [] };

    for (const keyStr of keys) {
      try {
        const trimmedKey = keyStr.trim().toUpperCase();
        if (!/^[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}$/.test(trimmedKey)) {
          results.errors.push({ key: trimmedKey, error: 'Invalid format' });
          results.skipped++;
          continue;
        }

        const existing = await Key.findOne({ key: trimmedKey });
        if (existing) {
          results.skipped++;
          continue;
        }

        await Key.create({ key: trimmedKey, status: 'active' });
        results.added++;
      } catch (error) {
        results.errors.push({ key: keyStr, error: error.message });
        results.skipped++;
      }
    }

    res.json({
      success: true,
      results,
    });
  } catch (error) {
    console.error('Error adding keys:', error);
    res.status(500).json({ error: 'Failed to add keys' });
  }
});

module.exports = router;
