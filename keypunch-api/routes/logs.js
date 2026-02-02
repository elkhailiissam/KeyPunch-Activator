const express = require('express');
const router = express.Router();
const ActivationLog = require('../models/ActivationLog');
const LogReport = require('../models/LogReport');
const authenticateApiKey = require('../middleware/auth');
const { decryptRequest, encryptResponse } = require('../middleware/decrypt');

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

router.post('/store/encrypted', authenticateApiKey, decryptRequest, async (req, res) => {
  try {
    const apiKeyDoc = req.apiKey;
    const { productKey, status, installOutput, activateOutput, errorCode, errorMessage, deviceFingerprint, deliveryToken } = req.decryptedBody || req.body;

    if (!productKey || !status || !deviceFingerprint) {
      return sendEncrypted(res, {
        success: false,
        error: 'Missing required fields: productKey, status, deviceFingerprint'
      }, req.headers['x-api-key'], 400);
    }

    const log = new ActivationLog({
      apiKeyId: apiKeyDoc._id,
      deviceFingerprint,
      productKey,
      status: status.toUpperCase(),
      installOutput: installOutput || '',
      activateOutput: activateOutput || '',
      errorCode: errorCode || '',
      errorMessage: errorMessage || '',
      deliveryToken: deliveryToken || '',
      timestamp: new Date()
    });

    await log.save();

    sendEncrypted(res, {
      success: true,
      logId: log._id.toString()
    }, req.headers['x-api-key']);
  } catch (error) {
    console.error('Error storing log:', error);
    sendEncrypted(res, {
      success: false,
      error: 'Failed to store log'
    }, req.headers['x-api-key'], 500);
  }
});

router.post('/fetch/encrypted', authenticateApiKey, decryptRequest, async (req, res) => {
  try {
    const apiKeyDoc = req.apiKey;
    const { deviceFingerprint, limit = 100 } = req.decryptedBody || req.body;

    const query = { apiKeyId: apiKeyDoc._id };
    if (deviceFingerprint) {
      query.deviceFingerprint = deviceFingerprint;
    }

    const logs = await ActivationLog.find(query)
      .sort({ timestamp: -1 })
      .limit(Math.min(limit, 500))
      .select('productKey status installOutput activateOutput errorCode errorMessage timestamp deliveryToken')
      .lean();

    const formattedLogs = logs.map(log => ({
      key: log.productKey,
      status: log.status,
      installOutput: log.installOutput,
      activateOutput: log.activateOutput,
      errorCode: log.errorCode,
      errorMessage: log.errorMessage,
      timestamp: log.timestamp.toISOString(),
      logId: log._id.toString()
    }));

    sendEncrypted(res, {
      success: true,
      logs: formattedLogs,
      count: formattedLogs.length
    }, req.headers['x-api-key']);
  } catch (error) {
    console.error('Error fetching logs:', error);
    sendEncrypted(res, {
      success: false,
      error: 'Failed to fetch logs'
    }, req.headers['x-api-key'], 500);
  }
});

router.post('/report/encrypted', authenticateApiKey, decryptRequest, async (req, res) => {
  try {
    const apiKeyDoc = req.apiKey;
    const { logId, reason, description } = req.decryptedBody || req.body;

    if (!logId || !reason) {
      return sendEncrypted(res, {
        success: false,
        error: 'Missing required fields: logId, reason'
      }, req.headers['x-api-key'], 400);
    }

    const log = await ActivationLog.findOne({ _id: logId, apiKeyId: apiKeyDoc._id });
    if (!log) {
      return sendEncrypted(res, {
        success: false,
        error: 'Log not found'
      }, req.headers['x-api-key'], 404);
    }

    const report = new LogReport({
      logId: log._id,
      apiKeyId: apiKeyDoc._id,
      reason,
      description: description || '',
      timestamp: new Date()
    });

    await report.save();

    sendEncrypted(res, {
      success: true,
      reportId: report._id.toString()
    }, req.headers['x-api-key']);
  } catch (error) {
    console.error('Error creating report:', error);
    sendEncrypted(res, {
      success: false,
      error: 'Failed to create report'
    }, req.headers['x-api-key'], 500);
  }
});

module.exports = router;

