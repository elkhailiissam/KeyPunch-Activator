const ApiKey = require('../models/ApiKey');

const authenticateApiKey = async (req, res, next) => {
  try {
    const apiKey = req.headers['x-api-key'] || req.query.apiKey;
    
    if (!apiKey) {
      return res.status(401).json({ 
        error: 'API key required',
        message: 'Please provide API key in X-API-Key header or apiKey query parameter'
      });
    }

    const candidates = await ApiKey.find({ isActive: true });
    if (!candidates.length) {
      return res.status(401).json({ error: 'No active API keys found' });
    }

    let keyDoc = null;
    for (const candidate of candidates) {
      const isValid = await candidate.verifyKey(apiKey);
      if (isValid) {
        keyDoc = candidate;
        break;
      }
    }

    if (!keyDoc) {
      return res.status(401).json({ error: 'Invalid API key' });
    }

    if (keyDoc.expiresAt && keyDoc.expiresAt < new Date()) {
      return res.status(401).json({ error: 'API key has expired' });
    }

    keyDoc.usageCount += 1;
    keyDoc.lastUsed = new Date();
    await keyDoc.save();

    req.apiKey = keyDoc;
    next();
  } catch (error) {
    console.error('Auth error:', error);
    res.status(500).json({ error: 'Authentication failed' });
  }
};

module.exports = authenticateApiKey;

