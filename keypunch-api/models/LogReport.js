const mongoose = require('mongoose');

const logReportSchema = new mongoose.Schema({
  logId: {
    type: mongoose.Schema.Types.ObjectId,
    ref: 'ActivationLog',
    required: true,
    index: true
  },
  apiKeyId: {
    type: mongoose.Schema.Types.ObjectId,
    ref: 'ApiKey',
    required: true,
    index: true
  },
  reason: {
    type: String,
    enum: ['invalid_key', 'activation_failed', 'wrong_edition', 'key_already_used', 'other'],
    required: true
  },
  description: {
    type: String,
    default: '',
    maxlength: 500
  },
  timestamp: {
    type: Date,
    default: Date.now,
    index: true
  }
}, {
  timestamps: true
});

logReportSchema.index({ logId: 1 });
logReportSchema.index({ apiKeyId: 1, timestamp: -1 });

module.exports = mongoose.model('LogReport', logReportSchema);

