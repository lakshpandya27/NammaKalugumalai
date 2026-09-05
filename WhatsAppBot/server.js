import express from 'express';
import cors from 'cors';
import makeWASocket, { DisconnectReason, initAuthCreds, BufferJSON, proto } from '@whiskeysockets/baileys';
import pino from 'pino';
import { MongoClient } from 'mongodb';

const app = express();
app.use(cors());
app.use(express.json());

const MONGO_URI = process.env.MONGO_URI || "mongodb+srv://lakshmanapandian777_db_user:lakshpandya27@cluster0.2xbzbbi.mongodb.net/?retryWrites=true&w=majority&appName=Cluster0";
const DB_NAME = process.env.DB_NAME || "NammaKalugumalaiDb";
const BOT_PHONE_NUMBER = '919345867601';

let sock;
let isReady = false;

// Custom MongoDB Auth State Provider for Baileys
async function useMongoAuthState(collection) {
  const writeData = async (data, id) => {
    await collection.replaceOne(
      { _id: id },
      { _id: id, value: JSON.stringify(data, BufferJSON.replacer) },
      { upsert: true }
    );
  };

  const readData = async (id) => {
    try {
      const doc = await collection.findOne({ _id: id });
      if (doc?.value) {
        return JSON.parse(doc.value, BufferJSON.reviver);
      }
    } catch (e) {
      console.error(`Error reading ${id} from MongoDB:`, e);
    }
    return null;
  };

  const removeData = async (id) => {
    try {
      await collection.deleteOne({ _id: id });
    } catch (e) {
      console.error(`Error deleting ${id} from MongoDB:`, e);
    }
  };

  const credsDoc = await readData('creds');
  const creds = credsDoc || initAuthCreds();

  return {
    state: {
      creds,
      keys: {
        get: async (type, ids) => {
          const data = {};
          await Promise.all(
            ids.map(async (id) => {
              let value = await readData(`${type}-${id}`);
              if (type === 'app-state-sync-key' && value) {
                value = proto.Message.AppStateSyncKeyData.fromObject(value);
              }
              data[id] = value;
            })
          );
          return data;
        },
        set: async (data) => {
          const tasks = [];
          for (const category in data) {
            for (const id in data[category]) {
              const value = data[category][id];
              const key = `${category}-${id}`;
              tasks.push(value ? writeData(value, key) : removeData(key));
            }
          }
          await Promise.all(tasks);
        }
      }
    },
    saveCreds: () => writeData(creds, 'creds')
  };
}

async function startWhatsAppBot() {
  try {
    const mongoClient = new MongoClient(MONGO_URI);
    await mongoClient.connect();
    console.log('✅ Connected to MongoDB Atlas for WhatsApp session persistence');
    const db = mongoClient.db(DB_NAME);
    const authCollection = db.collection('whatsapp_auth');

    const { state, saveCreds } = await useMongoAuthState(authCollection);

    sock = makeWASocket({
      auth: state,
      logger: pino({ level: 'silent' }),
      printQRInTerminal: false,
      browser: ['Ubuntu', 'Chrome', '20.0.04'],
    });

    sock.ev.on('creds.update', saveCreds);

    if (!sock.authState.creds.registered) {
      setTimeout(async () => {
        try {
          const code = await sock.requestPairingCode(BOT_PHONE_NUMBER);
          console.log('\n======================================================');
          console.log(` 🔑 WHATSAPP PAIRING CODE: ${code}`);
          console.log(' -> On your Bot Phone: Open WhatsApp > Linked Devices');
          console.log(' -> Tap "Link a Device" > "Link with phone number instead"');
          console.log('======================================================\n');
        } catch (err) {
          console.error('Failed to request pairing code:', err?.message || err);
        }
      }, 3000);
    }

    sock.ev.on('connection.update', (update) => {
      const { connection, lastDisconnect } = update;

      if (connection === 'close') {
        isReady = false;
        const shouldReconnect = lastDisconnect?.error?.output?.statusCode !== DisconnectReason.loggedOut;
        console.log('⚠️ [BOT] Connection closed. Reconnecting...', shouldReconnect);
        if (shouldReconnect) startWhatsAppBot();
      } else if (connection === 'open') {
        isReady = true;
        console.log('\n✅ [BOT READY] Free WhatsApp OTP Gateway is ONLINE & synced with MongoDB on port 5001!\n');
      }
    });
  } catch (err) {
    console.error('Failed to start WhatsApp bot:', err);
  }
}

app.post('/send-otp', async (req, res) => {
  console.log('\n➡️ Received API Request:', req.body);

  const { phone, otp, message } = req.body;
  if (!phone || !otp) {
    return res.status(400).json({ success: false, message: 'Phone and OTP are required' });
  }

  if (!isReady || !sock) {
    console.error('❌ Bot rejected request: WhatsApp is not fully connected yet.');
    return res.status(500).json({ success: false, message: 'WhatsApp bot is initializing. Try again in 5 seconds.' });
  }

  const cleanNumber = phone.replace(/[^0-9]/g, '');
  const recipientJid = (cleanNumber.startsWith('91') ? cleanNumber : `91${cleanNumber}`) + '@s.whatsapp.net';

  try {
    const [onWhatsApp] = await sock.onWhatsApp(recipientJid);

    if (!onWhatsApp || !onWhatsApp.exists) {
      console.error(`❌ Number ${phone} is not registered on WhatsApp.`);
      return res.status(404).json({ success: false, message: 'Number is not on WhatsApp.' });
    }

    const messageText = message || `*நம்ம கழுகுமலை (Namma Kalugumalai)*\n\nYour OTP is: *${otp}*`;
    await sock.sendMessage(onWhatsApp.jid, { text: messageText });

    console.log(`⚡ [SUCCESS] Sent OTP ${otp} to ${onWhatsApp.jid}`);
    return res.json({ success: true, message: 'OTP delivered via WhatsApp' });

  } catch (error) {
    console.error('❌ Failed to send WhatsApp message:', error);
    return res.status(500).json({ success: false, message: error.message });
  }
});

const PORT = process.env.BOT_PORT || 5001;
app.listen(PORT, () => {
  console.log(`🚀 Gateway API listening on port ${PORT}`);
  startWhatsAppBot();
});