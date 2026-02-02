const mongoose = require('mongoose');

const deliverySchema = new mongoose.Schema({
  apiKeyId: {
    type: mongoose.Schema.Types.ObjectId,
    ref: 'ApiKey',
    required: true,
  },
  keyId: {
    type: mongoose.Schema.Types.ObjectId,
    ref: 'Key',
    required: true,
  },
  keyValue: {
    type: String,
    required: true,
  },
  token: {
    type: String,
    required: true,
    unique: true,
  },
  status: {
    type: String,
    enum: ['pending', 'success', 'failed', 'expired', 'cancelled'],
    default: 'pending',
  },
  issuedAt: {
    type: Date,
    default: Date.now,
  },
  expiresAt: {
    type: Date,
    required: true,
  },
  resolvedAt: {
    type: Date,
    default: null,
  },
  errorCode: {
    type: String,
  },
  errorMessage: {
    type: String,
  },
  ipAddress: {
    type: String,
  },
  userAgent: {
    type: String,
  },
  deviceFingerprint: {
    type: String,
  },
}, {
  timestamps: true,
});

deliverySchema.index({ apiKeyId: 1, status: 1, issuedAt: -1 });
deliverySchema.index({ token: 1 }, { unique: true });

module.exports = mongoose.model('Delivery', deliverySchema);

