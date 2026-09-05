import React, { useState } from 'react';
import {
  Modal,
  View,
  Text,
  TextInput,
  TouchableOpacity,
  StyleSheet,
  ActivityIndicator,
  Alert,
  ScrollView,
  KeyboardAvoidingView,
  Platform,
} from 'react-native';
// import * as Location from 'expo-location';
import { ENDPOINTS, launchNativeUPI, orderViaWhatsApp } from '../config/api';

interface DeliveryAddressModalProps {
  visible: boolean;
  onClose: () => void;
  product: {
    postId: string;
    name: string;
    price: number;
    size?: string;
  } | null;
  mode: 'upi' | 'whatsapp';
}

export const DeliveryAddressModal: React.FC<DeliveryAddressModalProps> = ({
  visible,
  onClose,
  product,
  mode,
}) => {
  const [name, setName] = useState('');
  const [phone, setPhone] = useState('');
  const [street, setStreet] = useState('');
  const [landmark, setLandmark] = useState('');
  const [city, setCity] = useState('');
  const [pincode, setPincode] = useState('');
  const [loadingGps, setLoadingGps] = useState(false);
  const [submitting, setSubmitting] = useState(false);

  if (!product) return null;

  const handleGpsAutofill = async () => {
    try {
      setLoadingGps(true);
      const { status } = await Location.requestForegroundPermissionsAsync();
      if (status !== 'granted') {
        Alert.alert('Permission Denied', 'Please allow location permission to auto-fill your delivery area.');
        return;
      }

      const loc = await Location.getCurrentPositionAsync({ accuracy: Location.Accuracy.Balanced });
      const [place] = await Location.reverseGeocodeAsync({
        latitude: loc.coords.latitude,
        longitude: loc.coords.longitude,
      });

      if (place) {
        if (place.street || place.name) {
          setStreet(prev => prev || `${place.name || ''} ${place.street || ''}`.trim());
        }
        if (place.district || place.city || place.subregion) {
          setCity(place.city || place.district || place.subregion || '');
        }
        if (place.postalCode) {
          setPincode(place.postalCode);
        }
      }
    } catch (err) {
      Alert.alert('GPS Error', 'Could not detect address automatically. Please enter it manually.');
    } finally {
      setLoadingGps(false);
    }
  };

  const handleSubmit = async () => {
    if (!street.trim() || !city.trim() || !pincode.trim()) {
      Alert.alert('Missing Details', 'Please fill in Street Address, Town/City, and Pincode.');
      return;
    }

    setSubmitting(true);

    const orderPayload = {
      postId: product.postId,
      itemName: product.name,
      price: product.price,
      selectedSize: product.size || null,
      userId: 'guest-user',
      userName: name.trim() || 'Valued Customer',
      userPhone: phone.trim() || 'Not Provided',
      streetAddress: street.trim(),
      landmark: landmark.trim(),
      city: city.trim(),
      pincode: pincode.trim(),
      paymentMethod: mode === 'upi' ? 'UPI' : 'WhatsApp',
      paymentStatus: 'Pending',
    };

    try {
      await fetch(ENDPOINTS.CREATE_ORDER, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(orderPayload),
      });
    } catch (err) {
      console.warn('Backend order sync warning:', err);
    } finally {
      setSubmitting(false);
      onClose();

      const addressSummary = {
        name: name.trim(),
        phone: phone.trim(),
        street: street.trim(),
        landmark: landmark.trim(),
        city: city.trim(),
        pincode: pincode.trim(),
      };

      if (mode === 'upi') {
        launchNativeUPI(product.price, product.name);
      } else {
        orderViaWhatsApp(product.name, product.price, product.size, addressSummary);
      }
    }
  };

  return (
    <Modal visible={visible} animationType="slide" transparent onRequestClose={onClose}>
      <KeyboardAvoidingView
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
        style={styles.overlay}
      >
        <View style={styles.sheetContainer}>
          <View style={styles.header}>
            <View>
              <Text style={styles.title}>Delivery Address 📦</Text>
              <Text style={styles.subtitle}>{product.name} • {product.price}</Text>
            </View>
            <TouchableOpacity onPress={onClose} style={styles.closeBtn}>
              <Text style={styles.closeBtnText}>✕</Text>
            </TouchableOpacity>
          </View>

          <ScrollView showsVerticalScrollIndicator={false} contentContainerStyle={styles.body}>
            <TouchableOpacity
              style={styles.gpsBtn}
              onPress={handleGpsAutofill}
              disabled={loadingGps}
              activeOpacity={0.8}
            >
              {loadingGps ? (
                <ActivityIndicator color="#4f46e5" size="small" />
              ) : (
                <Text style={styles.gpsBtnText}>📍 Auto-Fill Current Location (GPS)</Text>
              )}
            </TouchableOpacity>

            <Text style={styles.label}>Recipient Name</Text>
            <TextInput
              style={styles.input}
              placeholder="e.g. Manikandan"
              placeholderTextColor="#64748b"
              value={name}
              onChangeText={setName}
            />

            <Text style={styles.label}>Contact Phone Number</Text>
            <TextInput
              style={styles.input}
              placeholder="e.g. 9876543210"
              placeholderTextColor="#64748b"
              keyboardType="phone-pad"
              value={phone}
              onChangeText={setPhone}
            />

            <Text style={styles.label}>Door No / Street / Area *</Text>
            <TextInput
              style={styles.input}
              placeholder="e.g. 14/B, Sannathi Street"
              placeholderTextColor="#64748b"
              value={street}
              onChangeText={setStreet}
            />

            <Text style={styles.label}>Landmark (Near temple, bus stand, etc.)</Text>
            <TextInput
              style={styles.input}
              placeholder="e.g. Near Murugan Temple Arch"
              placeholderTextColor="#64748b"
              value={landmark}
              onChangeText={setLandmark}
            />

            <View style={styles.row}>
              <View style={{ flex: 1.2, marginRight: 8 }}>
                <Text style={styles.label}>Town / City *</Text>
                <TextInput
                  style={styles.input}
                  placeholder="e.g. Kalugumalai"
                  placeholderTextColor="#64748b"
                  value={city}
                  onChangeText={setCity}
                />
              </View>

              <View style={{ flex: 1 }}>
                <Text style={styles.label}>Pincode *</Text>
                <TextInput
                  style={styles.input}
                  placeholder="628552"
                  placeholderTextColor="#64748b"
                  keyboardType="numeric"
                  maxLength={6}
                  value={pincode}
                  onChangeText={setPincode}
                />
              </View>
            </View>

            <TouchableOpacity
              style={[styles.submitBtn, mode === 'upi' ? styles.upiSubmit : styles.waSubmit]}
              onPress={handleSubmit}
              disabled={submitting}
              activeOpacity={0.8}
            >
              {submitting ? (
                <ActivityIndicator color="#ffffff" />
              ) : (
                <Text style={styles.submitBtnText}>
                  {mode === 'upi' ? '⚡ Proceed to Pay (UPI)' : '💬 Send Order on WhatsApp'}
                </Text>
              )}
            </TouchableOpacity>
          </ScrollView>
        </View>
      </KeyboardAvoidingView>
    </Modal>
  );
};

const styles = StyleSheet.create({
  overlay: {
    flex: 1,
    backgroundColor: 'rgba(0, 0, 0, 0.7)',
    justifyContent: 'flex-end',
  },
  sheetContainer: {
    backgroundColor: '#0f172a',
    borderTopLeftRadius: 20,
    borderTopRightRadius: 20,
    maxHeight: '90%',
    paddingBottom: 24,
    borderWidth: 1,
    borderColor: '#334155',
  },
  header: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    paddingHorizontal: 20,
    paddingTop: 18,
    paddingBottom: 12,
    borderBottomWidth: 1,
    borderBottomColor: '#1e293b',
  },
  title: {
    fontSize: 18,
    fontWeight: '700',
    color: '#f8fafc',
  },
  subtitle: {
    fontSize: 13,
    color: '#94a3b8',
    marginTop: 2,
  },
  closeBtn: {
    padding: 6,
    borderRadius: 16,
    backgroundColor: '#1e293b',
  },
  closeBtnText: {
    color: '#94a3b8',
    fontSize: 16,
    fontWeight: 'bold',
  },
  body: {
    paddingHorizontal: 20,
    paddingTop: 14,
  },
  gpsBtn: {
    backgroundColor: 'rgba(79, 70, 229, 0.15)',
    borderWidth: 1,
    borderColor: '#4f46e5',
    paddingVertical: 10,
    borderRadius: 10,
    alignItems: 'center',
    marginBottom: 16,
  },
  gpsBtnText: {
    color: '#818cf8',
    fontWeight: '600',
    fontSize: 13,
  },
  label: {
    fontSize: 12,
    fontWeight: '600',
    color: '#cbd5e1',
    marginBottom: 6,
  },
  input: {
    backgroundColor: '#1e293b',
    borderRadius: 8,
    paddingHorizontal: 12,
    paddingVertical: 10,
    color: '#f8fafc',
    fontSize: 14,
    borderWidth: 1,
    borderColor: '#334155',
    marginBottom: 14,
  },
  row: {
    flexDirection: 'row',
  },
  submitBtn: {
    paddingVertical: 14,
    borderRadius: 10,
    alignItems: 'center',
    marginTop: 10,
    marginBottom: 20,
  },
  upiSubmit: {
    backgroundColor: '#4f46e5',
  },
  waSubmit: {
    backgroundColor: '#16a34a',
  },
  submitBtnText: {
    color: '#ffffff',
    fontWeight: '700',
    fontSize: 15,
  },
});