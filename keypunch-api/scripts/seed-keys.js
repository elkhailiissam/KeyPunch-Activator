// Script to seed initial keys into MongoDB
// Usage: node scripts/seed-keys.js <keys-file.txt>

const mongoose = require('mongoose');
const Key = require('../models/Key');
const fs = require('fs');
const path = require('path');
require('dotenv').config();

const MONGODB_URI = process.env.MONGODB_URI || 'mongodb://localhost:27017/keypunch';

async function seedKeys() {
  try {
    // Connect to MongoDB
    await mongoose.connect(MONGODB_URI, {
      useNewUrlParser: true,
      useUnifiedTopology: true,
    });
    console.log('✅ Connected to MongoDB');

    // Read keys file
    const keysFile = process.argv[2] || path.join(__dirname, '../../sample_keys.txt');
    if (!fs.existsSync(keysFile)) {
      console.error(`❌ Keys file not found: ${keysFile}`);
      process.exit(1);
    }

    const content = fs.readFileSync(keysFile, 'utf-8');
    const lines = content.split('\n').map(line => line.trim()).filter(line => line);

    const keyPattern = /^[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}$/;
    const validKeys = lines.filter(line => keyPattern.test(line.toUpperCase()));

    console.log(`📝 Found ${validKeys.length} valid keys in file`);

    let added = 0;
    let skipped = 0;

    for (const keyStr of validKeys) {
      const key = keyStr.toUpperCase();
      try {
        const existing = await Key.findOne({ key });
        if (existing) {
          console.log(`⏭️  Skipped (exists): ${key}`);
          skipped++;
          continue;
        }

        await Key.create({ key, status: 'active' });
        console.log(`✅ Added: ${key}`);
        added++;
      } catch (error) {
        console.error(`❌ Error adding ${key}:`, error.message);
        skipped++;
      }
    }

    console.log(`\n📊 Summary:`);
    console.log(`   Added: ${added}`);
    console.log(`   Skipped: ${skipped}`);
    console.log(`   Total: ${validKeys.length}`);

    await mongoose.disconnect();
    console.log('✅ Disconnected from MongoDB');
  } catch (error) {
    console.error('❌ Error:', error);
    process.exit(1);
  }
}

seedKeys();

