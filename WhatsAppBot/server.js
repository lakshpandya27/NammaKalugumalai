import express from 'express';
import cors from 'cors';
import makeWASocket, { useMultiFileAuthState, DisconnectReason } from '@whiskeysockets/baileys';
import qrcode from 'qrcode-terminal';
import pino from 'pino';

const app = express();
app.use(cors());
app.use(express.json());

let sock;

async function startWhatsAppBot() {
  const { state, saveCreds } = await useMultiFileAuthState('auth_info_baileys');
  
  sock = makeWASocket({
    auth: state,
    logger: pino({ level: 'silent' }),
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
      const shouldReconnect = lastDisconnect?.error?.output?.statusCode !== DisconnectReason.loggedOut;
      console.log('[BOT] Connection closed. Reconnecting...', shouldReconnect);
      if (shouldReconnect) startWhatsAppBot();
    } else if (connection === 'open') {
      console.log('\n✅ [BOT READY] Free WhatsApp OTP Gateway is ONLINE on port 5001!\n');
    }
  });
}

// HTTP endpoint called by ASP.NET Core API
app.post('/send-otp', async (req, res) => {
  const { phone, otp } = req.body;
  if (!phone || !otp) {
    return res.status(400).json({ success: false, message: 'Phone and OTP are required' });
  }

  // Format Indian phone numbers (e.g. 919876543210@s.whatsapp.net)
  const cleanNumber = phone.replace(/[^0-9]/g, '');
  const recipientJid = (cleanNumber.startsWith('91') ? cleanNumber : `91${cleanNumber}`) + '@s.whatsapp.net';

  try {
    const messageText = `*நம்ம கழுகுமலை (Namma Kalugumalai)*\n\nYour One-Time Password (OTP) for verification is: *${otp}*\n\n_Valid for 5 minutes. Do not share this with anyone._`;

    await sock.sendMessage(recipientJid, { text: messageText });
    console.log(`⚡ [SUCCESS] Sent OTP ${otp} to ${recipientJid}`);
    return res.json({ success: true, message: 'OTP delivered via WhatsApp' });
  } catch (error) {
    console.error('❌ Failed to send WhatsApp message:', error);
    return res.status(500).json({ success: false, message: error.message });
  }
});

app.listen(5001, () => {
  console.log('🚀 Gateway listening on http://localhost:5001');
  startWhatsAppBot();
});
