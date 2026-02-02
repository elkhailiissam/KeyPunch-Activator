const mongoose = require('mongoose');
const bcrypt = require('bcrypt');

const apiKeySchema = new mongoose.Schema({
  key: {
    type: String,
    required: true,
    unique: true,
    trim: true
  },
  hashedKey: {
    type: String,
    required: true
  },
  name: {
    type: String,
    default: 'Default API Key'
  },
  isActive: {
    type: Boolean,
    default: true
  },
  usageCount: {
    type: Number,
    default: 0
  },
  lastUsed: {
    type: Date,
    default: null
  },
  credits: {
    type: Number,
    default: 0,
    min: 0
  },
  nonReportedRequests: {
    type: Number,
    default: 0,
    min: 0
  },
  createdAt: {
    type: Date,
    default: Date.now
  },
  expiresAt: {
    type: Date,
    default: null
  }
}, {
  timestamps: true
});

apiKeySchema.pre('save', async function(next) {
  if (this.isModified('hashedKey') && this.hashedKey && this.hashedKey.startsWith('KP-')) {
    this.hashedKey = await bcrypt.hash(this.hashedKey, 10);
  }
  next();
});

apiKeySchema.methods.verifyKey = async function(providedKey) {
  return await bcrypt.compare(providedKey, this.hashedKey);
};

module.exports = mongoose.model('ApiKey', apiKeySchema);

