import { getValidImageUrl } from '../utils/mediaHelper';
import React, { useState, useEffect } from 'react';
import {
  Modal,
  View,
  Text,
  TextInput,
  TouchableOpacity,
  ScrollView,
  StyleSheet,
  ActivityIndicator,
  Alert,
  Image,
  Platform,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import * as ImagePicker from 'expo-image-picker';
import { API_BASE_URL } from '../config/api';

interface AddProductModalProps {
  visible: boolean;
  onClose: () => void;
  onSuccess: () => void;
  productToEdit?: any | null; // Pass product here to enable Edit mode
}

const CATEGORIES = ['Men Fashion', 'Women Fashion', 'Textiles', 'Groceries', 'Temple News', 'General', 'Services'];

export const AddProductModal: React.FC<AddProductModalProps> = ({ visible, onClose, onSuccess, productToEdit }) => {
  const [title, setTitle] = useState('');
  const [titleTamil, setTitleTamil] = useState('');
  const [category, setCategory] = useState('Men Fashion');
  const [price, setPrice] = useState('');
  const [sizes, setSizes] = useState('S, M, L');
  const [caption, setCaption] = useState('');
  
  const [mediaUri, setMediaUri] = useState<string | null>(null);
  const [mediaType, setMediaType] = useState<'image' | 'video' | null>(null);
  const [loading, setLoading] = useState(false);

  const isEditing = !!productToEdit?.id;

  // Pre-fill fields when editing, or reset when adding
  useEffect(() => {
    if (productToEdit) {
      setTitle(productToEdit.title || '');
      setTitleTamil(productToEdit.titleTamil || '');
      setCategory(productToEdit.category || 'Men Fashion');
      setPrice(productToEdit.items?.[0]?.price?.toString() || '');
      setSizes(productToEdit.items?.[0]?.sizes?.join(', ') || 'Standard');
      setCaption(productToEdit.caption || '');
      setMediaUri(productToEdit.mediaUrl ? `${API_BASE_URL.replace(/\/$/, '')}${productToEdit.mediaUrl}` : null);
      setMediaType(productToEdit.mediaType || 'image');
    } else {
      setTitle('');
      setTitleTamil('');
      setCategory('Men Fashion');
      setPrice('');
      setSizes('S, M, L');
      setCaption('');
      setMediaUri(null);
      setMediaType(null);
    }
  }, [productToEdit, visible]);

  const pickMedia = async () => {
    const result = await ImagePicker.launchImageLibraryAsync({
      mediaTypes: ['images', 'videos'],
      allowsEditing: true,
      quality: 0.8,
    });

    if (!result.canceled) {
      setMediaUri(result.assets[0].uri);
      setMediaType(result.assets[0].type === 'video' ? 'video' : 'image');
    }
  };

  const handleSave = async () => {
    if (!title.trim()) {
      Alert.alert('Validation', 'Please enter a product title');
      return;
    }
    if (!price.trim() || isNaN(Number(price))) {
      Alert.alert('Validation', 'Please enter a valid price');
      return;
    }

    setLoading(true);
    try {
      let finalMediaUrl = productToEdit?.mediaUrl || null;

      // Only upload a new file if a new local media URI was picked
      if (mediaUri && mediaUri !== productToEdit?.mediaUrl && !mediaUri.startsWith('http')) {
        const formData = new FormData();
        const filename = mediaUri.split('/').pop() || (mediaType === 'video' ? 'video.mp4' : 'image.jpg');
        
if (Platform.OS === 'web') {
  const response = await fetch(mediaUri);
  const blob = await response.blob();
  const ext = mediaType === 'video' ? 'video/mp4' : 'image/png';
  const fileObj = new File([blob], filename.includes('.') ? filename : (mediaType === 'video' ? 'upload.mp4' : 'upload.png'), { type: ext });
  formData.append('file', fileObj);
} else {
  // Mobile Android/iOS Fix: Fetch the URI into a Blob first
  const response = await fetch(mediaUri);
  const blob = await response.blob();
  
  const cleanName = filename ? String(filename) : (mediaType === 'video' ? 'video.mp4' : 'image.jpg');
  
  // Append the blob instead of the object
  formData.append('file', blob, cleanName);
}

        const uploadUrl = API_BASE_URL.replace(/\/$/, '') + '/api/media/upload';
        const uploadRes = await fetch(uploadUrl, {
          method: 'POST',
          body: formData,
        });

        if (!uploadRes.ok) {
          throw new Error('Failed to upload media file');
        }

        const uploadData = await uploadRes.json();
        finalMediaUrl = uploadData.url || uploadData.path || uploadData.mediaUrl;
      }

      const parsedSizes = sizes.split(',').map((s) => s.trim()).filter(Boolean);
      const payload = {
        title: title.trim(),
        titleTamil: titleTamil.trim(),
        category,
        categoryId: category,
        mediaUrl: finalMediaUrl,
        mediaType: mediaType || 'image',
        caption: caption.trim(),
        items: [
          {
            name: title.trim(),
            price: parseFloat(price),
            sizes: parsedSizes.length > 0 ? parsedSizes : ['Standard'],
          },
        ],
      };

      const endpointUrl = isEditing
        ? `${API_BASE_URL.replace(/\/$/, '')}/api/posts/${productToEdit.id}`
        : `${API_BASE_URL.replace(/\/$/, '')}/api/posts`;

      const res = await fetch(endpointUrl, {
        method: isEditing ? 'PUT' : 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });

      if (res.ok) {
        Alert.alert('Success', isEditing ? 'Product updated successfully! ✏️' : 'Product added successfully! 🎉');
        onSuccess();
        onClose();
      } else {
        const err = await res.json();
        Alert.alert('Error', err.message || 'Failed to save product');
      }
    } catch (e: any) {
      Alert.alert('Error', e.message || 'Network error occurred');
    } finally {
      setLoading(false);
    }
  };

  return (
    <Modal visible={visible} animationType="slide" transparent={true} onRequestClose={onClose}>
      <View style={styles.overlay}>
        <View style={styles.modalCard}>
          <View style={styles.header}>
            <Text style={styles.headerTitle}>{isEditing ? '✏️ Edit Product' : '🛍️ Add New Product'}</Text>
            <TouchableOpacity onPress={onClose}>
              <Ionicons name="close-circle" size={26} color="#94a3b8" />
            </TouchableOpacity>
          </View>

          <ScrollView showsVerticalScrollIndicator={false}>
            <Text style={styles.label}>Product Title (English) *</Text>
            <TextInput style={styles.input} placeholder="e.g. Cotton T-Shirt" value={title} onChangeText={setTitle} />

            <Text style={styles.label}>Title (Tamil)</Text>
            <TextInput style={styles.input} placeholder="e.g. பருத்தி டி-சர்ட்" value={titleTamil} onChangeText={setTitleTamil} />

            <Text style={styles.label}>Category</Text>
            <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.catScroll}>
              {CATEGORIES.map((cat) => (
                <TouchableOpacity key={cat} style={[styles.catPill, category === cat && styles.catPillActive]} onPress={() => setCategory(cat)}>
                  <Text style={[styles.catPillText, category === cat && styles.catPillTextActive]}>{cat}</Text>
                </TouchableOpacity>
              ))}
            </ScrollView>

            <View style={styles.row}>
              <View style={{ flex: 1, marginRight: 8 }}>
                <Text style={styles.label}>Price () *</Text>
                <TextInput style={styles.input} placeholder="400" keyboardType="numeric" value={price} onChangeText={setPrice} />
              </View>
              <View style={{ flex: 1 }}>
                <Text style={styles.label}>Sizes (comma-separated)</Text>
                <TextInput style={styles.input} placeholder="S, M, L, XL" value={sizes} onChangeText={setSizes} />
              </View>
            </View>

            <Text style={styles.label}>Product Image / Video</Text>
            {mediaUri ? (
              <View style={styles.mediaPreviewContainer}>
                {mediaType === 'video' ? (
                  <View style={[styles.previewImage, { backgroundColor: '#e0e7ff', justifyContent: 'center', alignItems: 'center' }]}>
                    <Ionicons name="videocam" size={40} color="#512BD4" />
                  </View>
                ) : (
                  <Image source={{ uri: mediaUri }} style={styles.previewImage} />
                )}
                <TouchableOpacity style={styles.changeMediaBtn} onPress={pickMedia}>
                  <Ionicons name="sync-outline" size={16} color="#512BD4" />
                  <Text style={styles.changeMediaTxt}>Change File</Text>
                </TouchableOpacity>
              </View>
            ) : (
              <TouchableOpacity style={styles.pickImgBtn} onPress={pickMedia}>
                <Ionicons name="cloud-upload-outline" size={24} color="#512BD4" />
                <Text style={styles.pickImgTxt}>Choose Image or Video</Text>
              </TouchableOpacity>
            )}

            <Text style={styles.label}>Description / Caption</Text>
            <TextInput style={[styles.input, { height: 60 }]} placeholder="Stock details, specifications..." multiline value={caption} onChangeText={setCaption} />

            <TouchableOpacity style={styles.saveBtn} onPress={handleSave} disabled={loading}>
              {loading ? (
                <ActivityIndicator color="#fff" />
              ) : (
                <Text style={styles.saveBtnText}>{isEditing ? 'Save Changes' : 'Save & Publish Product'}</Text>
              )}
            </TouchableOpacity>
          </ScrollView>
        </View>
      </View>
    </Modal>
  );
};

const styles = StyleSheet.create({
  overlay: { flex: 1, backgroundColor: 'rgba(0,0,0,0.5)', justifyContent: 'flex-end' },
  modalCard: { backgroundColor: '#fff', borderTopLeftRadius: 24, borderTopRightRadius: 24, padding: 20, maxHeight: '90%' },
  header: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 },
  headerTitle: { fontSize: 18, fontWeight: '700', color: '#0f172a' },
  label: { fontSize: 12, fontWeight: '600', color: '#475569', marginBottom: 4, marginTop: 10 },
  input: { borderWidth: 1, borderColor: '#e2e8f0', borderRadius: 10, paddingHorizontal: 12, paddingVertical: 9, fontSize: 14, color: '#0f172a', backgroundColor: '#f8fafc' },
  catScroll: { flexDirection: 'row', marginBottom: 6 },
  catPill: { paddingHorizontal: 12, paddingVertical: 6, borderRadius: 16, backgroundColor: '#f1f5f9', marginRight: 8 },
  catPillActive: { backgroundColor: '#512BD4' },
  catPillText: { fontSize: 12, color: '#475569', fontWeight: '500' },
  catPillTextActive: { color: '#ffffff', fontWeight: '700' },
  row: { flexDirection: 'row' },
  pickImgBtn: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', backgroundColor: '#f0eef9', borderWidth: 1, borderColor: '#d1cbec', borderStyle: 'dashed', borderRadius: 12, padding: 16, marginTop: 4, marginBottom: 4 },
  pickImgTxt: { color: '#512BD4', fontWeight: '700', fontSize: 14, marginLeft: 8 },
  mediaPreviewContainer: { flexDirection: 'row', alignItems: 'center', marginTop: 4, marginBottom: 4 },
  previewImage: { width: 70, height: 70, borderRadius: 10, borderWidth: 1, borderColor: '#e2e8f0' },
  changeMediaBtn: { flexDirection: 'row', alignItems: 'center', marginLeft: 16, backgroundColor: '#f0eef9', paddingHorizontal: 12, paddingVertical: 8, borderRadius: 8 },
  changeMediaTxt: { color: '#512BD4', fontWeight: '700', fontSize: 12, marginLeft: 4 },
  saveBtn: { backgroundColor: '#512BD4', borderRadius: 12, paddingVertical: 13, alignItems: 'center', marginTop: 18, marginBottom: 15 },
  saveBtnText: { color: '#ffffff', fontSize: 15, fontWeight: '700' },
});