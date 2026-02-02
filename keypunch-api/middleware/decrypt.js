const crypto = require('crypto');

function decryptRequest(req, res, next) {
  try {
    const encryptedData = req.body.data;
    if (!encryptedData) {
      return res.status(400).json({ error: 'Encrypted data required' });
    }

    const apiKey = req.headers['x-api-key'];
    if (!apiKey) {
      return res.status(401).json({ error: 'API key required' });
    }

    const salt = 'KeyPunch2024SecureSalt';
    const iterations = 100000;
    const keyLength = 32;
    const key = crypto.pbkdf2Sync(apiKey, salt, iterations, keyLength, 'sha256');

    const encryptedBuffer = Buffer.from(encryptedData, 'base64');
    const nonceSize = 12;
    const tagSize = 16;
    
    const nonce = encryptedBuffer.slice(0, nonceSize);
    const tag = encryptedBuffer.slice(encryptedBuffer.length - tagSize);
    const ciphertext = encryptedBuffer.slice(nonceSize, encryptedBuffer.length - tagSize);

    const decipher = crypto.createDecipheriv('aes-256-gcm', key, nonce);
    decipher.setAuthTag(tag);
    
    let decrypted = decipher.update(ciphertext, null, 'utf8');
    decrypted += decipher.final('utf8');

    req.decryptedBody = JSON.parse(decrypted);
    next();
  } catch (error) {
    console.error('Decryption error:', error);
    const apiKey = req.headers['x-api-key'];
    if (apiKey) {
      try {
        const errorResponse = { success: false, error: 'Failed to decrypt request' };
        const encrypted = encryptResponse(errorResponse, apiKey);
        res.setHeader('Content-Type', 'text/plain; charset=utf-8');
        return res.status(400).send(encrypted);
      } catch (encryptError) {
        console.error('Failed to encrypt error response:', encryptError);
      }
    }
    res.status(400).json({ error: 'Failed to decrypt request' });
  }
}

function encryptResponse(data, apiKey) {
  try {
    const salt = 'KeyPunch2024SecureSalt';
    const iterations = 100000;
    const keyLength = 32;
    const key = crypto.pbkdf2Sync(apiKey, salt, iterations, keyLength, 'sha256');

    const nonce = crypto.randomBytes(12);
    const cipher = crypto.createCipheriv('aes-256-gcm', key, nonce);

    const dataString = JSON.stringify(data);
    let encrypted = cipher.update(dataString, 'utf8');
    encrypted = Buffer.concat([encrypted, cipher.final()]);
    
    const tag = cipher.getAuthTag();
    const encryptedWithTag = Buffer.concat([encrypted, tag]);
    const encryptedWithNonce = Buffer.concat([nonce, encryptedWithTag]);

    return encryptedWithNonce.toString('base64');
  } catch (error) {
    console.error('Encryption error:', error);
    throw error;
  }
}

module.exports = { decryptRequest, encryptResponse };

