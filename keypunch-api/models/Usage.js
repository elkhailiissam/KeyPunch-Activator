const mongoose = require('mongoose');

const usageSchema = new mongoose.Schema({
  apiKeyId: {
    type: mongoose.Schema.Types.ObjectId,
    ref: 'ApiKey',
    required: true
  },
  keyAttempted: {
    type: String,
    required: true
  },
  success: {
    type: Boolean,
    default: false
  },
  deliveryToken: {
    type: String,
    default: null,
    index: true,
  },
  ipAddress: {
    type: String
  },
  userAgent: {
    type: String
  },
  timestamp: {
    type: Date,
    default: Date.now
  },
  errorCode: {
    type: String
  },
  errorMessage: {
    type: String
  },
  resultAt: {
    type: Date,
    default: null
  }
}, {
  timestamps: true
});

// Index for analytics
usageSchema.index({ apiKeyId: 1, timestamp: -1 });
usageSchema.index({ success: 1, timestamp: -1 });

module.exports = mongoose.model('Usage', usageSchema);

