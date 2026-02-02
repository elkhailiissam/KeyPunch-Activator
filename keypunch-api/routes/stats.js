const express = require('express');
const router = express.Router();
const Key = require('../models/Key');
const Usage = require('../models/Usage');
const ApiKey = require('../models/ApiKey');
const authenticateApiKey = require('../middleware/auth');

router.get('/', authenticateApiKey, async (req, res) => {
  try {
    const totalKeys = await Key.countDocuments();
    const activeKeys = await Key.countDocuments({ status: 'active' });
    const usedKeys = await Key.countDocuments({ status: 'used' });
    const invalidKeys = await Key.countDocuments({ status: 'invalid' });

    const totalUsage = await Usage.countDocuments();
    const successfulUsage = await Usage.countDocuments({ success: true });
    const failedUsage = await Usage.countDocuments({ success: false });

    const yesterday = new Date();
    yesterday.setDate(yesterday.getDate() - 1);
    const recentUsage = await Usage.countDocuments({ timestamp: { $gte: yesterday } });

    res.json({
      success: true,
      stats: {
        keys: {
          total: totalKeys,
          active: activeKeys,
          used: usedKeys,
          invalid: invalidKeys
        },
        usage: {
          total: totalUsage,
          successful: successfulUsage,
          failed: failedUsage,
          recent24h: recentUsage
        },
        apiKey: {
          usageCount: req.apiKey.usageCount,
          lastUsed: req.apiKey.lastUsed
        }
      }
    });
  } catch (error) {
    console.error('Error fetching stats:', error);
    res.status(500).json({ error: 'Failed to fetch statistics' });
  }
});

router.get('/credits', authenticateApiKey, async (req, res) => {
  try {
    res.json({
      success: true,
      credits: req.apiKey.credits || 0
    });
  } catch (error) {
    console.error('Error fetching credits:', error);
    res.status(500).json({ error: 'Failed to fetch credits' });
  }
});

module.exports = router;

