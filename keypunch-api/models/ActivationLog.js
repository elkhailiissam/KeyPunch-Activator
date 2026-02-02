const mongoose = require('mongoose');

const activationLogSchema = new mongoose.Schema({
  apiKeyId: {
    type: mongoose.Schema.Types.ObjectId,
    ref: 'ApiKey',
    required: true,
    index: true
  },
  deviceFingerprint: {
    type: String,
    required: true,
    index: true
  },
  productKey: {
    type: String,
    required: true
  },
  status: {
    type: String,
    enum: ['SUCCESS', 'FAILED'],
    required: true,
    index: true
  },
  installOutput: {
    type: String,
    default: ''
  },
  activateOutput: {
    type: String,
    default: ''
  },
  errorCode: {
    type: String,
    default: ''
  },
  errorMessage: {
    type: String,
    default: ''
  },
  timestamp: {
    type: Date,
    default: Date.now,
    index: true
  },
  deliveryToken: {
    type: String,
    default: ''
  }
}, {
  timestamps: true
});

activationLogSchema.index({ apiKeyId: 1, timestamp: -1 });
activationLogSchema.index({ deviceFingerprint: 1, timestamp: -1 });

module.exports = mongoose.model('ActivationLog', activationLogSchema);

