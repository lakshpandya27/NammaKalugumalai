import express from 'express';
import cors from 'cors';
import makeWASocket, { useMultiFileAuthState, DisconnectReason } from '@whiskeysockets/baileys';
import qrcode from 'qrcode-terminal';
import pino from 'pino';

const app = express();
app.use(cors());
app.use(express.json());

let sock;
let isReady = false; // Tracks if WhatsApp is actually connected and synced

async function startWhatsAppBot() {
  const { state, saveCreds } = await useMultiFileAuthState('auth_info_baileys');

  sock = makeWASocket({
    auth: state,
    logger: pino({ level: 'silent' }), // Suppress massive baileys logs
    printQRInTerminal: false,
  });

  sock.ev.on('creds.update', saveCreds);

  sock.ev.on('connection.update', (update) => {
    const { connection, lastDisconnect, qr } = update;

    if (qr) {
      console.log('\n======================================================');
      console.log('SCAN THIS QR CODE WITH YOUR WHATSAPP (Linked Devices):');
      console.log('======================================================\n');
      qrcode.generate(qr, { small: true });
    }

    if (connection === 'close') {
      isReady = false;
      const shouldReconnect = lastDisconnect?.error?.output?.statusCode !== DisconnectReason.loggedOut;
      console.log('⚠️ [BOT] Connection closed. Reconnecting...', shouldReconnect);
      if (shouldReconnect) startWhatsAppBot();
    } else if (connection === 'open') {
      isReady = true;
      console.log('\n✅ [BOT READY] Free WhatsApp OTP Gateway is ONLINE on port 5001!\n');
    }
  });
}

// HTTP endpoint called by ASP.NET Core API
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

  // Format Indian phone numbers
  const cleanNumber = phone.replace(/[^0-9]/g, '');
  const recipientJid = (cleanNumber.startsWith('91') ? cleanNumber : `91${cleanNumber}`) + '@s.whatsapp.net';

  try {
    // 1. Verify the number actually exists on WhatsApp to prevent crashes
    const [onWhatsApp] = await sock.onWhatsApp(recipientJid);
    
    if (!onWhatsApp || !onWhatsApp.exists) {
      console.error(`❌ Number ${phone} is not registered on WhatsApp.`);
      return res.status(404).json({ success: false, message: 'Number is not on WhatsApp.' });
    }

    // 2. Use the beautiful message formatted by the C# backend
    const messageText = message || `*நம்ம கழுகுமலை (Namma Kalugumalai)*\n\nYour OTP is: *${otp}*`;

    // 3. Send it!
    await sock.sendMessage(onWhatsApp.jid, { text: messageText });
    
    console.log(`⚡ [SUCCESS] Sent OTP ${otp} to ${onWhatsApp.jid}`);
    return res.json({ success: true, message: 'OTP delivered via WhatsApp' });
    
  } catch (error) {
    console.error('❌ Failed to send WhatsApp message:', error);
    return res.status(500).json({ success: false, message: error.message });
  }
});

app.listen(5001, () => {
  console.log('🚀 Gateway API listening on http://localhost:5001');
  startWhatsAppBot();
});