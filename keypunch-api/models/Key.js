const mongoose = require('mongoose');

const keySchema = new mongoose.Schema({
  key: {
    type: String,
    required: true,
    unique: true,
    trim: true,
    match: /^[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}$/
  },
  status: {
    type: String,
    enum: ['active', 'used', 'invalid', 'blocked', 'failed'],
    default: 'active'
  },
  usedCount: {
    type: Number,
    default: 0
  },
  lastUsed: {
    type: Date,
    default: null
  },
  lastErrorCode: {
    type: String,
    default: null
  },
  lastErrorMessage: {
    type: String,
    default: null
  },
  createdAt: {
    type: Date,
    default: Date.now
  },
  notes: {
    type: String,
    default: ''
  }
}, {
  timestamps: true
});

// Index for faster queries
keySchema.index({ status: 1, createdAt: -1 });

module.exports = mongoose.model('Key', keySchema);

