const express = require('express');
const router = express.Router();
const ApiKey = require('../models/ApiKey');
const crypto = require('crypto');

router.post('/generate', async (req, res) => {
  try {
    const { name, expiresInDays } = req.body;

    const apiKey = 'KP-' + crypto.randomBytes(24).toString('hex').toUpperCase();
    
    const keyData = {
      key: apiKey,
      hashedKey: apiKey,
      name: name || 'Default API Key',
      isActive: true
    };

    if (expiresInDays) {
      const expiresAt = new Date();
      expiresAt.setDate(expiresAt.getDate() + expiresInDays);
      keyData.expiresAt = expiresAt;
    }

    const keyDoc = await ApiKey.create(keyData);

    res.json({
      success: true,
      message: 'API key generated successfully',
      apiKey: apiKey,
      keyId: keyDoc._id,
      expiresAt: keyDoc.expiresAt
    });
  } catch (error) {
    console.error('Error generating API key:', error);
    res.status(500).json({ error: 'Failed to generate API key' });
  }
});

router.get('/list', async (req, res) => {
  try {
    const keys = await ApiKey.find()
      .select('name isActive usageCount lastUsed createdAt expiresAt -_id')
      .sort({ createdAt: -1 });

    res.json({
      success: true,
      keys: keys
    });
  } catch (error) {
    console.error('Error listing API keys:', error);
    res.status(500).json({ error: 'Failed to list API keys' });
  }
});

router.post('/deactivate/:keyId', async (req, res) => {
  try {
    const { keyId } = req.params;
    const key = await ApiKey.findByIdAndUpdate(
      keyId,
      { isActive: false },
      { new: true }
    );

    if (!key) {
      return res.status(404).json({ error: 'API key not found' });
    }

    res.json({
      success: true,
      message: 'API key deactivated'
    });
  } catch (error) {
    console.error('Error deactivating API key:', error);
    res.status(500).json({ error: 'Failed to deactivate API key' });
  }
});

module.exports = router;

