import { getValidImageUrl } from '../utils/mediaHelper';
import React, { useState } from 'react';
import {
  View,
  Text,
  TextInput,
  TouchableOpacity,
  StyleSheet,
  ScrollView,
  Alert,
  Platform,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { ENDPOINTS } from '../config/api';
import { PostDto, TaggedItemDto, PurchaseType } from '../types';

const PRESET_CATEGORIES = [
  { id: 'LocalNews', label: 'Local News (உள்ளூர் செய்திகள்)' },
  { id: 'TempleFestivals', label: 'Temple Festivals (கோவில் திருவிழா)' },
  { id: 'BusinessOffers', label: 'Business & Offers (வணிக சலுகைகள்)' },
  { id: 'Handicrafts', label: 'Handicrafts (கைவினைப்பொருட்கள்)' },
  { id: 'FoodAndDining', label: 'Food & Dining (உணவு)' },
];

export default function AdminScreen() {
  const [title, setTitle] = useState('');
  const [titleTamil, setTitleTamil] = useState('');
  const [mediaUrl, setMediaUrl] = useState('');
  const [selectedCategory, setSelectedCategory] = useState(PRESET_CATEGORIES[0].id);
  const [customCategory, setCustomCategory] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);

  const [items, setItems] = useState<TaggedItemDto[]>([]);

  const [itemName, setItemName] = useState('');
  const [itemNameTamil, setItemNameTamil] = useState('');
  const [itemPrice, setItemPrice] = useState('');
  const [itemOriginalPrice, setItemOriginalPrice] = useState('');
  const [itemSizes, setItemSizes] = useState('');
  const [purchaseType, setPurchaseType] = useState<PurchaseType>(PurchaseType.WhatsAppInquiry);
  const [showItemForm, setShowItemForm] = useState(false);

  const handleAddTaggedItem = () => {
    if (!itemName.trim() || !itemPrice.trim()) {
      alertHelper('Required', 'Product Name and Price are required.');
      return;
    }

    const newItem: TaggedItemDto = {
      name: itemName.trim(),
      nameTamil: itemNameTamil.trim() || undefined,
      price: parseFloat(itemPrice) || 0,
      originalPrice: itemOriginalPrice ? parseFloat(itemOriginalPrice) : undefined,
      purchaseType: purchaseType,
      sizes: itemSizes
        .split(',')
        .map((s) => s.trim())
        .filter(Boolean),
    };

    setItems([...items, newItem]);

    setItemName('');
    setItemNameTamil('');
    setItemPrice('');
    setItemOriginalPrice('');
    setItemSizes('');
    setShowItemForm(false);
  };

  const handleRemoveItem = (index: number) => {
    setItems(items.filter((_, i) => i !== index));
  };

  const alertHelper = (title: string, message: string) => {
    if (Platform.OS === 'web') {
      window.alert(`${title}: ${message}`);
    } else {
      Alert.alert(title, message);
    }
  };

  const handleCreatePost = async () => {
    if (!title.trim() || !mediaUrl.trim()) {
      alertHelper('Validation Error', 'Post Title and Image URL are required.');
      return;
    }

    setIsSubmitting(true);
    const finalCategory = customCategory.trim() || selectedCategory;

    const payload: PostDto = {
      title: title.trim(),
      titleTamil: titleTamil.trim() || undefined,
      category: finalCategory,
      mediaUrl: mediaUrl.trim(),
      createdAt: new Date().toISOString(),
      items: items,
    };

    try {
      const response = await fetch(ENDPOINTS.CREATE_POST, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });

      if (response.ok) {
        alertHelper('Success', 'Post and tagged products published successfully!');
        setTitle('');
        setTitleTamil('');
        setMediaUrl('');
        setCustomCategory('');
        setItems([]);
      } else {
        alertHelper('Error', 'Failed to save to database. Status: ' + response.status);
      }
    } catch (err: any) {
      alertHelper('Network Error', err.message);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ScrollView style={styles.container} contentContainerStyle={styles.contentContainer}>
      <Text style={styles.headerTitle}>Create & Publish Post</Text>

      <Text style={styles.sectionHeading}>1. Category</Text>
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.categoryScroll}>
        {PRESET_CATEGORIES.map((cat) => (
          <TouchableOpacity
            key={cat.id}
            style={[
              styles.categoryChip,
              selectedCategory === cat.id && !customCategory && styles.categoryChipActive,
            ]}
            onPress={() => {
              setSelectedCategory(cat.id);
              setCustomCategory('');
            }}
          >
            <Text
              style={[
                styles.categoryChipText,
                selectedCategory === cat.id && !customCategory && styles.categoryChipTextActive,
              ]}
            >
              {cat.label}
            </Text>
          </TouchableOpacity>
        ))}
      </ScrollView>

      <TextInput
        style={styles.input}
        placeholder="Or type custom category name..."
        value={customCategory}
        onChangeText={setCustomCategory}
      />

      <Text style={styles.sectionHeading}>2. Post Details</Text>
      <Text style={styles.label}>Post Title (English) *</Text>
      <TextInput
        style={styles.input}
        placeholder="e.g. Traditional Kalugumalai Brass Lamps"
        value={title}
        onChangeText={setTitle}
      />

      <Text style={styles.label}>Post Title (Tamil)</Text>
      <TextInput
        style={styles.input}
        placeholder="e.g. கழுகுமலை பாரம்பரிய பித்தளை விளக்குகள்"
        value={titleTamil}
        onChangeText={setTitleTamil}
      />

      <Text style={styles.label}>Media Image URL *</Text>
      <TextInput
        style={styles.input}
        placeholder="https://images.unsplash.com/... or direct image link"
        value={mediaUrl}
        onChangeText={setMediaUrl}
      />

      <View style={styles.itemSectionHeader}>
        <Text style={styles.sectionHeading}>3. Tagged Products ({items.length})</Text>
        <TouchableOpacity
          style={styles.addItemButton}
          onPress={() => setShowItemForm(!showItemForm)}
        >
          <Ionicons name={showItemForm ? 'close' : 'add'} size={18} color="#fff" />
          <Text style={styles.addItemButtonText}>
            {showItemForm ? 'Cancel' : 'Add Product'}
          </Text>
        </TouchableOpacity>
      </View>

      {items.map((item, index) => (
        <View key={index} style={styles.itemCard}>
          <View style={{ flex: 1 }}>
            <Text style={styles.itemCardTitle}>{item.name}</Text>
            {item.nameTamil ? <Text style={styles.itemCardSub}>{item.nameTamil}</Text> : null}
            <View style={styles.itemPriceRow}>
              <Text style={styles.itemPrice}>{item.price}</Text>
              {item.originalPrice ? (
                <Text style={styles.itemOriginalPrice}>{item.originalPrice}</Text>
              ) : null}
              <Text style={styles.itemTypeBadge}>
                {item.purchaseType === PurchaseType.WhatsAppInquiry ? '💬 WhatsApp' : '⚡ Direct'}
              </Text>
            </View>
            {item.sizes && item.sizes.length > 0 && (
              <Text style={styles.itemSizes}>Sizes: {item.sizes.join(', ')}</Text>
            )}
          </View>
          <TouchableOpacity onPress={() => handleRemoveItem(index)} style={styles.deleteButton}>
            <Ionicons name="trash-outline" size={20} color="#e53935" />
          </TouchableOpacity>
        </View>
      ))}

      {showItemForm && (
        <View style={styles.itemForm}>
          <Text style={styles.itemFormTitle}>New Tagged Product</Text>

          <Text style={styles.label}>Product Name (English) *</Text>
          <TextInput
            style={styles.input}
            placeholder="e.g. Handcrafted Brass Lamp (10 inch)"
            value={itemName}
            onChangeText={setItemName}
          />

          <Text style={styles.label}>Product Name (Tamil)</Text>
          <TextInput
            style={styles.input}
            placeholder="e.g. பித்தளை கைவினை விளக்கு"
            value={itemNameTamil}
            onChangeText={setItemNameTamil}
          />

          <View style={styles.row}>
            <View style={{ flex: 1, marginRight: 8 }}>
              <Text style={styles.label}>Price () *</Text>
              <TextInput
                style={styles.input}
                placeholder="1499"
                keyboardType="numeric"
                value={itemPrice}
                onChangeText={setItemPrice}
              />
            </View>
            <View style={{ flex: 1, marginLeft: 8 }}>
              <Text style={styles.label}>Original Price ()</Text>
              <TextInput
                style={styles.input}
                placeholder="2499"
                keyboardType="numeric"
                value={itemOriginalPrice}
                onChangeText={setItemOriginalPrice}
              />
            </View>
          </View>

          <Text style={styles.label}>Sizes / Options (Comma separated)</Text>
          <TextInput
            style={styles.input}
            placeholder="Small, Medium, Large or 6 inch, 10 inch"
            value={itemSizes}
            onChangeText={setItemSizes}
          />

          <Text style={styles.label}>Inquiry / Checkout Method</Text>
          <View style={styles.radioRow}>
            <TouchableOpacity
              style={[
                styles.radioButton,
                purchaseType === PurchaseType.WhatsAppInquiry && styles.radioButtonActive,
              ]}
              onPress={() => setPurchaseType(PurchaseType.WhatsAppInquiry)}
            >
              <Text
                style={[
                  styles.radioText,
                  purchaseType === PurchaseType.WhatsAppInquiry && styles.radioTextActive,
                ]}
              >
                💬 WhatsApp Chat
              </Text>
            </TouchableOpacity>

            <TouchableOpacity
              style={[
                styles.radioButton,
                purchaseType === PurchaseType.DirectCheckout && styles.radioButtonActive,
              ]}
              onPress={() => setPurchaseType(PurchaseType.DirectCheckout)}
            >
              <Text
                style={[
                  styles.radioText,
                  purchaseType === PurchaseType.DirectCheckout && styles.radioTextActive,
                ]}
              >
                ⚡ Direct Order
              </Text>
            </TouchableOpacity>
          </View>

          <TouchableOpacity style={styles.confirmItemButton} onPress={handleAddTaggedItem}>
            <Text style={styles.confirmItemButtonText}>Save Tagged Product</Text>
          </TouchableOpacity>
        </View>
      )}

      <TouchableOpacity
        style={[styles.submitButton, isSubmitting && { opacity: 0.6 }]}
        onPress={handleCreatePost}
        disabled={isSubmitting}
      >
        <Text style={styles.submitButtonText}>
          {isSubmitting ? 'Publishing to Database...' : '🚀 Publish Complete Post'}
        </Text>
      </TouchableOpacity>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: '#f8f9fa' },
  contentContainer: { padding: 20, paddingBottom: 60 },
  headerTitle: { fontSize: 24, fontWeight: '800', color: '#1a1a2e', marginBottom: 20 },
  sectionHeading: { fontSize: 16, fontWeight: '700', color: '#333', marginTop: 12, marginBottom: 8 },
  categoryScroll: { flexDirection: 'row', marginBottom: 12 },
  categoryChip: {
    backgroundColor: '#fff',
    borderWidth: 1,
    borderColor: '#ddd',
    paddingVertical: 8,
    paddingHorizontal: 14,
    borderRadius: 20,
    marginRight: 8,
  },
  categoryChipActive: { backgroundColor: '#512BD4', borderColor: '#512BD4' },
  categoryChipText: { fontSize: 13, color: '#555', fontWeight: '500' },
  categoryChipTextActive: { color: '#fff', fontWeight: '700' },
  label: { fontSize: 13, fontWeight: '600', color: '#444', marginBottom: 4 },
  input: {
    backgroundColor: '#fff',
    borderWidth: 1,
    borderColor: '#e0e0e0',
    borderRadius: 8,
    padding: 12,
    fontSize: 14,
    marginBottom: 14,
  },
  row: { flexDirection: 'row' },
  itemSectionHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginTop: 10,
    marginBottom: 8,
  },
  addItemButton: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#512BD4',
    paddingVertical: 6,
    paddingHorizontal: 12,
    borderRadius: 6,
  },
  addItemButtonText: { color: '#fff', fontWeight: '600', fontSize: 13, marginLeft: 4 },
  itemCard: {
    flexDirection: 'row',
    backgroundColor: '#fff',
    padding: 12,
    borderRadius: 8,
    borderWidth: 1,
    borderColor: '#e8e8e8',
    marginBottom: 10,
    alignItems: 'center',
  },
  itemCardTitle: { fontSize: 15, fontWeight: '700', color: '#222' },
  itemCardSub: { fontSize: 13, color: '#666', marginTop: 2 },
  itemPriceRow: { flexDirection: 'row', alignItems: 'center', marginTop: 6 },
  itemPrice: { fontSize: 15, fontWeight: '700', color: '#2e7d32', marginRight: 8 },
  itemOriginalPrice: { fontSize: 13, color: '#999', textDecorationLine: 'line-through', marginRight: 10 },
  itemTypeBadge: { fontSize: 12, backgroundColor: '#f0f0f0', paddingHorizontal: 6, paddingVertical: 2, borderRadius: 4 },
  itemSizes: { fontSize: 12, color: '#777', marginTop: 4 },
  deleteButton: { padding: 8 },
  itemForm: {
    backgroundColor: '#f0f3ff',
    padding: 16,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: '#d0d8ff',
    marginBottom: 16,
  },
  itemFormTitle: { fontSize: 16, fontWeight: '700', color: '#512BD4', marginBottom: 12 },
  radioRow: { flexDirection: 'row', marginBottom: 14 },
  radioButton: {
    flex: 1,
    padding: 10,
    backgroundColor: '#fff',
    borderWidth: 1,
    borderColor: '#ccc',
    borderRadius: 6,
    alignItems: 'center',
    marginRight: 6,
  },
  radioButtonActive: { backgroundColor: '#512BD4', borderColor: '#512BD4' },
  radioText: { fontSize: 12, fontWeight: '600', color: '#555' },
  radioTextActive: { color: '#fff', fontWeight: '700' },
  confirmItemButton: {
    backgroundColor: '#2e7d32',
    padding: 12,
    borderRadius: 8,
    alignItems: 'center',
    marginTop: 4,
  },
  confirmItemButtonText: { color: '#fff', fontWeight: '700', fontSize: 14 },
  submitButton: {
    backgroundColor: '#512BD4',
    padding: 16,
    borderRadius: 10,
    alignItems: 'center',
    marginTop: 20,
  },
  submitButtonText: { color: '#fff', fontWeight: '800', fontSize: 16 },
});
