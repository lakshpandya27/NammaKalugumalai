import { DeliveryAddressModal } from '../components/DeliveryAddressModal';
import { getValidImageUrl } from '../utils/mediaHelper';
import React, { useEffect, useState, useCallback } from 'react';
import {
  View,
  Text,
  FlatList,
  Image,
  StyleSheet,
  TouchableOpacity,
  ActivityIndicator,
  RefreshControl,
  Share,
  Dimensions,
} from 'react-native';
import { API_BASE_URL, getFullMediaUrl, launchNativeUPI, orderViaWhatsApp } from '../config/api';

const { width } = Dimensions.get('window');

interface MarketItem {
  name: string;
  price: number;
  sizes?: string[];
}

interface Post {
  id: string;
  title: string;
  titleTamil?: string;
  category: string;
  mediaUrl: string;
  caption?: string;
  items?: MarketItem[];
  likesCount?: number;
  createdAt: string;
}

export default function FeedScreen() {
  const [posts, setPosts] = useState<Post[]>([]);
  const [selectedCheckoutProduct, setSelectedCheckoutProduct] = useState<{
    postId: string;
    name: string;
    price: number;
    size?: string;
  } | null>(null);
  const [checkoutMode, setCheckoutMode] = useState<'upi' | 'whatsapp'>('upi');
  const [loading, setLoading] = useState<boolean>(true);
  const [selectedCheckoutProduct, setSelectedCheckoutProduct] = useState<{
    postId: string;
    name: string;
    price: number;
    size?: string;
  } | null>(null);
  const [checkoutMode, setCheckoutMode] = useState<'upi' | 'whatsapp'>('upi');
  const [refreshing, setRefreshing] = useState<boolean>(false);
  const [selectedCheckoutProduct, setSelectedCheckoutProduct] = useState<{
    postId: string;
    name: string;
    price: number;
    size?: string;
  } | null>(null);
  const [checkoutMode, setCheckoutMode] = useState<'upi' | 'whatsapp'>('upi');

  const fetchFeed = useCallback(async () => {
    try {
      const res = await fetch(`${API_BASE_URL}/api/posts`);
      const data = await res.json();

      // UNWRAP: Handles both paginated { items: [...] } and raw [...]
      const postList: Post[] = Array.isArray(data) ? data : (data.items || []);
      setPosts(postList);
    } catch (err) {
      console.error('[Feed Fetch Error]:', err);
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, []);

  useEffect(() => {
    fetchFeed();
  }, [fetchFeed]);

  const onRefresh = () => {
    setRefreshing(true);
    fetchFeed();
  };

  const handleShare = async (post: Post) => {
    try {
      await Share.share({
        message: `${post.title} - ${post.titleTamil || ''}\nCheck this out on Namma Kalugumalai!\n${getFullMediaUrl(post.mediaUrl)}`,
      });
    } catch (e) {
      console.error(e);
    }
  };

  const renderPost = ({ item }: { item: Post }) => {
    const marketItem = item.items && item.items.length > 0 ? item.items[0] : null;
    const mediaUri = getValidImageUrl(item.mediaUrl || item.imageUrl);

    return (
      <View style={styles.card}>
        {/* Header */}
        <View style={styles.cardHeader}>
          <View style={{ flex: 1 }}>
            <Text style={styles.title}>{item.title}</Text>
            {!!item.titleTamil && <Text style={styles.titleTamil}>{item.titleTamil}</Text>}
          </View>
          <View style={styles.badge}>
            <Text style={styles.badgeText}>{item.category || 'General'}</Text>
          </View>
        </View>

        {/* Media */}
        <Image
          source={{ uri: mediaUri }}
          style={styles.media}
          resizeMode="cover"
        />

        {/* Caption */}
        {!!item.caption && <Text style={styles.caption}>{item.caption}</Text>}

        {/* Tagged Product Box */}
        {marketItem && (
          <View style={styles.productBox}>
            <View style={styles.productInfoRow}>
              <View style={{ flex: 1 }}>
                <Text style={styles.productName}>{marketItem.name}</Text>
                {marketItem.sizes && marketItem.sizes.length > 0 && (
                  <Text style={styles.sizesText}>Sizes: {marketItem.sizes.join(', ')}</Text>
                )}
              </View>
              <Text style={styles.price}>{marketItem.price}</Text>
            </View>

            {/* 1-Tap Action Buttons */}
            <View style={styles.actionRow}>
              <TouchableOpacity
                style={[styles.btn, styles.btnUpi]}
                onPress={() => { setSelectedCheckoutProduct({ postId: item.id || item._id, name: marketItem.name, price: marketItem.price, size: marketItem.sizes?.[0] }); setCheckoutMode('upi'); }}
                activeOpacity={0.8}
              >
                <Text style={styles.btnText}>⚡ 1-Tap UPI</Text>
              </TouchableOpacity>

              <TouchableOpacity
                style={[styles.btn, styles.btnWa]}
                onPress={() => { setSelectedCheckoutProduct({ postId: item.id || item._id, name: marketItem.name, price: marketItem.price, size: marketItem.sizes?.[0] }); setCheckoutMode('whatsapp'); }}
                activeOpacity={0.8}
              >
                <Text style={styles.btnText}>💬 WhatsApp</Text>
              </TouchableOpacity>
            </View>
          </View>
        )}

        {/* Social Row */}
        <View style={styles.socialRow}>
          <TouchableOpacity style={styles.socialBtn} onPress={() => alert(`Liked ${item.title}!`)}>
            <Text style={styles.socialText}>❤️ Like</Text>
          </TouchableOpacity>
          <TouchableOpacity style={styles.socialBtn} onPress={() => handleShare(item)}>
            <Text style={styles.socialText}>📤 Share</Text>
          </TouchableOpacity>
        </View>
      </View>
    );
  };

  if (loading && !refreshing) {
    return (
      <View style={styles.centered}>
        <ActivityIndicator size="large" color="#6366f1" />
        <Text style={styles.loadingText}>Loading Namma Kalugumalai Feeds...</Text>
      </View>
    );
  }

  return (
    <View style={styles.container}>
      {/* App Bar */}
      <View style={styles.appBar}>
        <View>
          <Text style={styles.appBarTitle}>👑 நம்ம கழுகுமலை</Text>
          <Text style={styles.appBarSub}>Local Marketplace & Feeds</Text>
        </View>
        <TouchableOpacity style={styles.refreshIconBtn} onPress={onRefresh}>
          <Text style={{ fontSize: 18 }}>🔄</Text>
        </TouchableOpacity>
      </View>

      <FlatList
        data={posts}
        keyExtractor={(item) => item.id}
        renderItem={renderPost}
        contentContainerStyle={styles.listContent}
        refreshControl={<RefreshControl refreshing={refreshing} onRefresh={onRefresh} tintColor="#6366f1" />}
        ListEmptyComponent={
          <View style={styles.emptyBox}>
            <Text style={{ fontSize: 44, marginBottom: 10 }}>🛍️</Text>
            <Text style={styles.emptyTitle}>No Posts Yet</Text>
            <Text style={styles.emptySub}>Pull down to refresh or add posts from the Admin Portal.</Text>
          </View>
        }
      />
      <DeliveryAddressModal
        visible={!!selectedCheckoutProduct}
        product={selectedCheckoutProduct}
        mode={checkoutMode}
        onClose={() => setSelectedCheckoutProduct(null)}
      />
    </View>
  );
};
const styles = StyleSheet.create({
  container: { flex: 1, background: '#0f172a' },
  centered: { flex: 1, justifyContent: 'center', alignItems: 'center', background: '#0f172a' },
  loadingText: { color: '#94a3b8', marginTop: 12, fontSize: 14 },
  appBar: {
    background: '#1e1b4b',
    paddingHorizontal: 18,
    paddingTop: 45,
    paddingBottom: 14,
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  appBarTitle: { fontSize: 20, fontWeight: 'bold', color: '#c7d2fe' },
  appBarSub: { fontSize: 11, color: '#94a3b8', marginTop: 2 },
  refreshIconBtn: { background: '#312e81', padding: 8, borderRadius: 20 },
  listContent: { paddingVertical: 12, paddingHorizontal: 14 },
  card: {
    background: '#1e293b',
    borderRadius: 16,
    marginBottom: 16,
    borderWidth: 1,
    borderColor: '#334155',
    overflow: 'hidden',
  },
  cardHeader: {
    padding: 14,
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
  },
  title: { fontSize: 16, fontWeight: 'bold', color: '#f8fafc' },
  titleTamil: { fontSize: 13, color: '#a5b4fc', marginTop: 2 },
  badge: { background: '#312e81', paddingHorizontal: 8, paddingVertical: 4, borderRadius: 6 },
  badgeText: { fontSize: 11, fontWeight: 'bold', color: '#c7d2fe' },
  media: { width: '100%', height: 260, background: '#020617' },
  caption: { color: '#94a3b8', fontSize: 13, paddingHorizontal: 14, paddingTop: 10 },
  productBox: {
    margin: 14,
    padding: 12,
    background: '#0f172a',
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#4338ca',
  },
  productInfoRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  productName: { fontSize: 15, fontWeight: 'bold', color: '#ffffff' },
  sizesText: { fontSize: 11, color: '#94a3b8', marginTop: 2 },
  price: { fontSize: 20, fontWeight: 'bold', color: '#22c55e' },
  actionRow: { flexDirection: 'row', gap: 8, marginTop: 10 },
  btn: { flex: 1, paddingVertical: 10, borderRadius: 8, alignItems: 'center', justifyContent: 'center' },
  btnUpi: { background: '#4f46e5' },
  btnWa: { background: '#16a34a' },
  btnText: { color: '#ffffff', fontWeight: 'bold', fontSize: 13 },
  socialRow: { flexDirection: 'row', paddingHorizontal: 14, paddingBottom: 12, gap: 10 },
  socialBtn: { background: '#334155', paddingHorizontal: 14, paddingVertical: 6, borderRadius: 6 },
  socialText: { color: '#f8fafc', fontSize: 12, fontWeight: '600' },
  emptyBox: { padding: 40, alignItems: 'center', justifyContent: 'center' },
  emptyTitle: { fontSize: 18, fontWeight: 'bold', color: '#cbd5e1' },
  emptySub: { fontSize: 13, color: '#64748b', textAlign: 'center', marginTop: 6 },
});