import { AddProductModal } from './src/components/AddProductModal';
import React, { useState, useEffect } from 'react';
import { View, Text, FlatList, Image, TextInput, TouchableOpacity, StyleSheet, ActivityIndicator, Modal, ScrollView, Share, Linking, Platform, Alert } from 'react-native';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import { NavigationContainer } from '@react-navigation/native';
import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { Ionicons } from '@expo/vector-icons';
import * as ImagePicker from 'expo-image-picker';
import { API_BASE_URL, ENDPOINTS, PostQueryParams } from './src/config/api';
import { PostDto, TaggedItemDto, UserProfileDto, CategoryDto } from './src/types';
import { getUserSession, saveUserSession, clearUserSession } from './src/utils/storage';

let WebViewComponent: any = null;
try { WebViewComponent = require('react-native-webview').WebView; } catch {}

const BRAND_IMAGE = { uri: 'https://images.unsplash.com/photo-1618005182384-a83a8bd57fbe?w=800' };
const ADMIN_UPI_ID = 'lakshmanapandian777-1@oksbi';
const ADMIN_PHONE = '9345867601';
const ADMIN_BUSINESS_NAME = 'Namma Kalugumalai';

const getPostImageUri = (item: any): string | null => {
  const url = item?.mediaUrl || item?.imageUrl || item?.MediaUrl || item?.ImageUrl || item?.image;
  if (!url || typeof url !== 'string' || url.trim() === '') return null;
  const trimmed = url.trim();
  if (trimmed.startsWith('http://') || trimmed.startsWith('https://')) return trimmed;
  const cleanBase = API_BASE_URL.endsWith('/') ? API_BASE_URL.slice(0, -1) : API_BASE_URL;
  return `${cleanBase}${trimmed.startsWith('/') ? trimmed : `/${trimmed}`}`;
};

const isVideoMedia = (item: any): boolean => {
  const url = (item?.mediaUrl || item?.imageUrl || '').toLowerCase();
  return item?.mediaType === 'video' || url.endsWith('.mp4') || url.endsWith('.mov') || url.endsWith('.webm');
};

function SplashScreen() {
  return (
    <View style={styles.splashContainer}>
      <Image source={BRAND_IMAGE} style={StyleSheet.absoluteFillObject} resizeMode="cover" />
      <View style={styles.splashLoadingBox}>
        <ActivityIndicator size="large" color="#512BD4" />
        <Text style={styles.splashLoadingText}>நம்ம கழுகுமலை (Loading...)</Text>
      </View>
    </View>
  );
}

const UniversalVideoPlayer = ({ uri, style, controls = false }: { uri: string; style: any; controls?: boolean }) => {
  if (Platform.OS === 'web') {
    return <video src={uri} style={{ width: '100%', height: '100%', objectFit: 'cover' }} autoPlay muted={!controls} loop controls={controls} playsInline />;
  }
  if (WebViewComponent) {
    const html = `<!DOCTYPE html><html><head><meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0"><style>* { margin:0; padding:0; box-sizing:border-box; background-color:#000; overflow:hidden; } html, body { width:100%; height:100%; display:flex; justify-content:center; align-items:center; } video { width:100%; height:100%; object-fit:cover; }</style></head><body><video src="${uri}" ${controls ? 'controls' : 'autoplay muted loop playsinline'} preload="auto"></video></body></html>`;
    return (
      <View style={[style, { overflow: 'hidden', backgroundColor: '#000' }]}>
        <WebViewComponent source={{ html }} style={{ flex: 1, backgroundColor: '#000' }} allowsInlineMediaPlayback mediaPlaybackRequiresUserAction={false} javaScriptEnabled domStorageEnabled scrollEnabled={false} />
      </View>
    );
  }
  return (
    <View style={[style, { backgroundColor: '#1e1b4b', justifyContent: 'center', alignItems: 'center' }]}>
      <Ionicons name="play-circle" size={44} color="#fff" />
      <Text style={{ color: '#fff', fontSize: 11, fontWeight: '700', marginTop: 4 }}>Video Preview</Text>
    </View>
  );
};

function FeedScreen({ user, onRequireAuth }: { user: UserProfileDto | null; onRequireAuth?: () => void }) {
  const [posts, setPosts] = useState<PostDto[]>([]);
  const [categories, setCategories] = useState<CategoryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchQuery, setSearchQuery] = useState('');
  const [selectedCategory, setSelectedCategory] = useState('All');
  const [hasProductsOnly, setHasProductsOnly] = useState(false);
  const [under500Filter, setUnder500Filter] = useState(false);
  const [sortBy, setSortBy] = useState('newest');
  const [detailedPost, setDetailedPost] = useState<PostDto | null>(null);
  const [selectedSize, setSelectedSize] = useState('');
  const [utrModalVisible, setUtrModalVisible] = useState(false);
  const [currentOrderId, setCurrentOrderId] = useState<string | null>(null);
  const [utrInput, setUtrInput] = useState('');
  const [submittingUtr, setSubmittingUtr] = useState(false);

  const currentUserId = user?.id || (user as any)?._id || (user as any)?.Id || '';

  const getLikesArray = (item: any): string[] => {
    return item?.likedByUserIds || item?.LikedByUserIds || item?.likes || [];
  };

  const fetchCategories = async () => {
    try {
      const res = await fetch(ENDPOINTS.GET_CATEGORIES);
      const data = await res.json();
      if (Array.isArray(data)) setCategories(data);
    } catch {}
  };

  const fetchPosts = async () => {
    try {
      setLoading(true);
      const params: PostQueryParams = {
        search: searchQuery.trim() || undefined,
        category: selectedCategory !== 'All' ? selectedCategory : undefined,
        hasProductsOnly: hasProductsOnly || undefined,
        maxPrice: under500Filter ? 500 : undefined,
        sortBy,
      };
      const res = await fetch(ENDPOINTS.GET_POSTS(params));
      const data = await res.json();
      const rawList = Array.isArray(data) ? data : (data.items || []);
      setPosts(rawList);
    } catch (err) {
      console.error('Error fetching posts:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { fetchCategories(); }, []);
  useEffect(() => {
    const d = setTimeout(fetchPosts, 300);
    return () => clearTimeout(d);
  }, [searchQuery, selectedCategory, hasProductsOnly, under500Filter, sortBy]);

  const handlePayViaUPI = async (item: TaggedItemDto, post: PostDto) => {
    if (!user) { onRequireAuth?.(); return; }
    const payload = {
      postId: post.id || '',
      itemName: item.name,
      price: item.price,
      selectedSize: selectedSize || (item.sizes && item.sizes[0]) || '',
      userId: currentUserId,
      userName: user.name,
      userPhone: user.phone,
      paymentMethod: 'UPI',
      status: 'Pending',
    };

    try {
      const res = await fetch(ENDPOINTS.CREATE_ORDER, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });
      const data = await res.json();
      if (data?.id) setCurrentOrderId(data.id);
    } catch {}

    const note = `Order_${item.name.replace(/[^a-zA-Z0-9]/g, '')}`;
    const upiUrl = `upi://pay?pa=${ADMIN_UPI_ID}&pn=${encodeURIComponent(ADMIN_BUSINESS_NAME)}&am=${item.price}&cu=INR&tn=${encodeURIComponent(note)}`;
    try {
      Platform.OS === 'web' ? window.open(upiUrl, '_blank') : await Linking.openURL(upiUrl);
    } catch {
      Linking.openURL(`https://wa.me/91${ADMIN_PHONE}?text=${encodeURIComponent(`UPI payment of Rs.${item.price} for ${item.name}`)}`);
    }
    setTimeout(() => setUtrModalVisible(true), 1500);
  };

  const handleWhatsAppOrder = (item: TaggedItemDto) => {
    const customer = user ? `${user.name} (${user.phone})` : 'Resident';
    const msg = `Hello, I want to order "${item.name}" (₹${item.price}${selectedSize ? ', Size: ' + selectedSize : ''}).\nCustomer: ${customer}`;
    Linking.openURL(`https://wa.me/91${ADMIN_PHONE}?text=${encodeURIComponent(msg)}`);
  };

  const handleSubmitUtr = async () => {
    if (!utrInput.trim() || utrInput.trim().length < 6) {
      return Platform.OS === 'web' ? window.alert('Please enter a valid 12-digit UTR') : Alert.alert('Error', 'Please enter a valid 12-digit UTR');
    }
    setSubmittingUtr(true);
    try {
      if (currentOrderId) {
        await fetch(`${API_BASE_URL}/api/orders/${currentOrderId}/submit-utr`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ utrNumber: utrInput.trim() }),
        });
      }
      setUtrModalVisible(false);
      setUtrInput('');
      Platform.OS === 'web' ? window.alert('✅ UPI Reference Submitted!') : Alert.alert('Success', '✅ UPI Reference Submitted!');
    } catch {} finally { setSubmittingUtr(false); }
  };

  const handleToggleLike = async (postId?: string) => {
    if (!postId) return;
    if (!user) { onRequireAuth?.(); return; }

    setPosts(prev => prev.map(p => {
      if (p.id === postId) {
        const list = getLikesArray(p);
        const isLiked = list.includes(currentUserId);
        const updatedList = isLiked ? list.filter(id => id !== currentUserId) : [...list, currentUserId];
        return { ...p, likedByUserIds: updatedList };
      }
      return p;
    }));

    try {
      await fetch(ENDPOINTS.LIKE_POST(postId), {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ userId: currentUserId }),
      });
    } catch (err) {
      console.error('Like persistence error:', err);
    }
  };

  return (
    <SafeAreaView style={styles.container}>
      <View style={styles.topBar}>
        <View>
          <Text style={styles.topTamil}>வணக்கம்,</Text>
          <Text style={styles.topName}>{user ? `Hi ${user.name}! 👋` : 'Welcome to Kalugumalai! 🏛️'}</Text>
        </View>
        <View style={styles.badge}>
          <Text style={styles.badgeText}>{user?.isAdmin ? '👑 Admin' : '📍 Kalugumalai'}</Text>
        </View>
      </View>

      <View style={styles.searchWrap}>
        <Ionicons name="search" size={18} color="#666" style={{ marginRight: 8 }} />
        <TextInput style={styles.searchInp} placeholder="Search shirts, sarees, food, news..." value={searchQuery} onChangeText={setSearchQuery} />
        {searchQuery ? (
          <TouchableOpacity onPress={() => setSearchQuery('')}>
            <Ionicons name="close-circle" size={18} color="#999" />
          </TouchableOpacity>
        ) : null}
      </View>

      <View style={{ backgroundColor: '#fff' }}>
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.catBarContent}>
          <TouchableOpacity style={styles.catItem} onPress={() => setSelectedCategory('All')}>
            <View style={[styles.catCircle, selectedCategory === 'All' ? styles.catCircleActive : null]}>
              <Text style={styles.catEmoji}>🏠</Text>
            </View>
            <Text style={[styles.catLabel, selectedCategory === 'All' ? styles.catLabelActive : null]}>All</Text>
          </TouchableOpacity>
          {categories.map(cat => (
            <TouchableOpacity key={cat.id} style={styles.catItem} onPress={() => setSelectedCategory(cat.name)}>
              <View style={[styles.catCircle, selectedCategory === cat.name ? styles.catCircleActive : null]}>
                <Text style={styles.catEmoji}>{cat.icon || '📦'}</Text>
              </View>
              <Text style={[styles.catLabel, selectedCategory === cat.name ? styles.catLabelActive : null]}>{cat.name}</Text>
            </TouchableOpacity>
          ))}
        </ScrollView>
      </View>

      <View style={styles.pillsRow}>
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ paddingHorizontal: 14 }}>
          <TouchableOpacity style={[styles.pill, hasProductsOnly ? styles.pillActive : null]} onPress={() => setHasProductsOnly(!hasProductsOnly)}>
            <Text style={[styles.pillText, hasProductsOnly ? styles.pillTextActive : null]}>🛍️ Products Only</Text>
          </TouchableOpacity>
          <TouchableOpacity style={[styles.pill, under500Filter ? styles.pillActive : null]} onPress={() => setUnder500Filter(!under500Filter)}>
            <Text style={[styles.pillText, under500Filter ? styles.pillTextActive : null]}>💰 Under ₹500</Text>
          </TouchableOpacity>
          <TouchableOpacity style={[styles.pill, sortBy === 'newest' ? styles.pillActive : null]} onPress={() => setSortBy('newest')}>
            <Text style={[styles.pillText, sortBy === 'newest' ? styles.pillTextActive : null]}>🆕 Newest</Text>
          </TouchableOpacity>
          <TouchableOpacity style={[styles.pill, sortBy === 'popular' ? styles.pillActive : null]} onPress={() => setSortBy('popular')}>
            <Text style={[styles.pillText, sortBy === 'popular' ? styles.pillTextActive : null]}>🔥 Popular</Text>
          </TouchableOpacity>
        </ScrollView>
      </View>

      {loading ? (
        <View style={styles.center}><ActivityIndicator size="large" color="#512BD4" /></View>
      ) : (
        <FlatList
          data={posts}
          keyExtractor={(item, index) => item.id || index.toString()}
          contentContainerStyle={{ paddingBottom: 20 }}
          ListEmptyComponent={
            <View style={styles.emptyView}>
              <Text style={styles.emptyTitle}>No posts found</Text>
              <Text style={styles.emptySub}>Try adjusting your filters or search</Text>
            </View>
          }
          renderItem={({ item }) => {
            const mediaUri = getPostImageUri(item);
            const isVideo = isVideoMedia(item);
            const product = item.items?.[0];
            const likesList = getLikesArray(item);
            const isLiked = currentUserId ? likesList.includes(currentUserId) : false;

            return (
              <View style={styles.postCard}>
                {item.category ? (
                  <View style={styles.categoryBadge}>
                    <Text style={styles.categoryBadgeText}>{item.category}</Text>
                  </View>
                ) : null}

                {/* Clickable Media and Content Body */}
                <TouchableOpacity activeOpacity={0.9} onPress={() => setDetailedPost(item)}>
                  {mediaUri ? (
                    <View style={styles.mediaWrapper}>
                      {isVideo ? (
                        <UniversalVideoPlayer uri={mediaUri} style={styles.postMedia} />
                      ) : (
                        <Image source={{ uri: mediaUri }} style={styles.postMedia} resizeMode="cover" />
                      )}
                      {isVideo ? (
                        <View style={styles.videoBadge}>
                          <Ionicons name="play" size={12} color="#fff" />
                          <Text style={styles.videoBadgeText}>Video</Text>
                        </View>
                      ) : null}
                    </View>
                  ) : (
                    <View style={styles.noImg}>
                      <Ionicons name="image-outline" size={40} color="#999" />
                    </View>
                  )}

                  <View style={styles.postDetails}>
                    <Text style={styles.postTitle}>{item.title}</Text>
                    {item.titleTamil ? <Text style={styles.postTamil}>{item.titleTamil}</Text> : null}

                    {product ? (
                      <>
                        <View style={styles.priceTag}>
                          <Text style={styles.priceTagText}>₹{product.price}</Text>
                        </View>
                        <View style={styles.upiAvailTag}>
                          <Ionicons name="checkmark-circle" size={14} color="#512BD4" />
                          <Text style={styles.upiAvailText}>UPI Available</Text>
                        </View>
                      </>
                    ) : null}
                  </View>
                </TouchableOpacity>

                {/* Action Bar */}
                <View style={styles.cardActions}>
                  <TouchableOpacity style={styles.actionBtn} onPress={() => handleToggleLike(item.id)}>
                    <Ionicons
                      name={isLiked ? "heart" : "heart-outline"}
                      size={20}
                      color={isLiked ? "#e53935" : "#555"}
                    />
                    <Text style={styles.actionTxt}>{likesList.length}</Text>
                  </TouchableOpacity>

                  <TouchableOpacity style={styles.actionBtn} onPress={() => setDetailedPost(item)}>
                    <Ionicons name="chatbubble-outline" size={18} color="#555" />
                    <Text style={styles.actionTxt}>Details</Text>
                  </TouchableOpacity>

                  {product ? (
                    <TouchableOpacity style={styles.buyBtn} onPress={() => setDetailedPost(item)}>
                      <Ionicons name="cart" size={14} color="#fff" />
                      <Text style={styles.buyBtnTxt}>Buy Now</Text>
                    </TouchableOpacity>
                  ) : null}
                </View>
              </View>
            );
          }}
        />
      )}

      {/* Detail Modal */}
      <Modal visible={!!detailedPost} animationType="slide" transparent={false} onRequestClose={() => setDetailedPost(null)}>
        {detailedPost ? (
          <SafeAreaView style={styles.container}>
            <View style={styles.detailHeader}>
              <TouchableOpacity onPress={() => setDetailedPost(null)}>
                <Ionicons name="arrow-back" size={24} color="#512BD4" />
              </TouchableOpacity>
              <Text style={styles.detailHeadTitle}>Product Details</Text>
            </View>
            <ScrollView>
              {getPostImageUri(detailedPost) ? (
                isVideoMedia(detailedPost) ? (
                  <UniversalVideoPlayer uri={getPostImageUri(detailedPost)!} style={styles.detailHero} controls />
                ) : (
                  <Image source={{ uri: getPostImageUri(detailedPost)! }} style={styles.detailHero} resizeMode="cover" />
                )
              ) : null}
              <View style={{ padding: 16 }}>
                <Text style={styles.detailMainTitle}>{detailedPost.title}</Text>
                {detailedPost.titleTamil ? <Text style={styles.detailMainTamil}>{detailedPost.titleTamil}</Text> : null}
                {detailedPost.items?.map((item, idx) => (
                  <View key={idx} style={styles.detailProdCard}>
                    <Text style={styles.prodName}>{item.name}</Text>
                    <Text style={styles.prodPrice}>₹{item.price}</Text>
                    {item.sizes && item.sizes.length > 0 ? (
                      <View style={styles.sizeRow}>
                        <Text style={styles.sizeLbl}>Sizes: </Text>
                        {item.sizes.map((size, sizeIdx) => (
                          <TouchableOpacity
                            key={sizeIdx}
                            style={[styles.sizeBox, selectedSize === size ? styles.sizeBoxActive : null]}
                            onPress={() => setSelectedSize(size)}
                          >
                            <Text style={[styles.sizeTxt, selectedSize === size ? styles.sizeTxtActive : null]}>{size}</Text>
                          </TouchableOpacity>
                        ))}
                      </View>
                    ) : null}
                    <TouchableOpacity style={styles.payUpiBtn} onPress={() => handlePayViaUPI(item, detailedPost)}>
                      <Ionicons name="wallet" size={18} color="#fff" />
                      <Text style={styles.payUpiTxt}>Pay via UPI</Text>
                    </TouchableOpacity>
                    <TouchableOpacity style={styles.waBtn} onPress={() => handleWhatsAppOrder(item)}>
                      <Ionicons name="logo-whatsapp" size={18} color="#fff" />
                      <Text style={styles.waBtnTxt}>Order on WhatsApp</Text>
                    </TouchableOpacity>
                  </View>
                ))}
                <View style={styles.descCard}>
                  <Text style={styles.descHead}>Description</Text>
                  <Text style={styles.descBody}>{detailedPost.caption || 'No description available'}</Text>
                </View>
              </View>
            </ScrollView>
          </SafeAreaView>
        ) : null}
      </Modal>

      {/* UTR Modal */}
      <Modal visible={utrModalVisible} animationType="fade" transparent={true} onRequestClose={() => setUtrModalVisible(false)}>
        <View style={styles.modalOverlay}>
          <View style={styles.utrBox}>
            <Text style={styles.utrTitle}>Submit UPI Reference</Text>
            <Text style={styles.utrSub}>Please enter the 12-digit UTR number from your UPI app.</Text>
            <TextInput
              style={styles.utrInp}
              placeholder="Enter UTR Number"
              value={utrInput}
              onChangeText={setUtrInput}
              keyboardType="number-pad"
              maxLength={12}
            />
            <TouchableOpacity style={styles.submitUtrBtn} onPress={handleSubmitUtr} disabled={submittingUtr}>
              {submittingUtr ? <ActivityIndicator color="#fff" /> : <Text style={styles.submitUtrTxt}>Submit Reference</Text>}
            </TouchableOpacity>
            <TouchableOpacity style={styles.textBtn} onPress={() => setUtrModalVisible(false)}>
              <Text style={styles.textBtnLabel}>Cancel</Text>
            </TouchableOpacity>
          </View>
        </View>
      </Modal>
    </SafeAreaView>
  );
}

function ProfileScreen({ user, onLogout, onLoginPrompt }: any) {
  if (!user) {
    return (
      <View style={{ flex: 1, justifyContent: 'center', alignItems: 'center', backgroundColor: '#f5f6f9' }}>
        <Ionicons name="person-circle-outline" size={80} color="#cbd5e1" />
        <Text style={{ fontSize: 18, fontWeight: '800', color: '#1a1a2e', marginTop: 16 }}>Welcome to Kalugumalai</Text>
        <Text style={{ fontSize: 13, color: '#666', marginTop: 8, marginBottom: 24, textAlign: 'center', paddingHorizontal: 40 }}>Please log in to view your profile.</Text>
        <TouchableOpacity style={{ backgroundColor: '#512BD4', paddingHorizontal: 24, paddingVertical: 12, borderRadius: 8 }} onPress={onLoginPrompt}><Text style={{ color: '#fff', fontWeight: '700', fontSize: 15 }}>Log In / Sign Up</Text></TouchableOpacity>
      </View>
    );
  }
  return (
    <>
      <Image source={BRAND_IMAGE} style={StyleSheet.absoluteFillObject} resizeMode="cover" />
      <SafeAreaView style={styles.profileOverlay}>
        <ScrollView contentContainerStyle={styles.profileBody}>
          <View style={styles.avatarWrap}>
            <Image source={{ uri: user.avatarUrl || 'https://picsum.photos/200' }} style={styles.avatarImg} />
            <Text style={styles.profileName}>{user.name}</Text>
            <Text style={styles.profilePhone}>{user.phone}</Text>
            <Text style={styles.profileLoc}>📍 {user.location || 'Kalugumalai'}</Text>
            {user.isAdmin ? <View style={styles.adminTag}><Text style={styles.adminTagTxt}>{user.isSuperAdmin ? '👑 Super Admin' : '🛡️ Admin Account'}</Text></View> : null}
          </View>
          <View style={styles.profileCard}>
            <View style={styles.profRow}><Text style={styles.profLbl}>ஊர் / Town:</Text><Text style={styles.profVal}>கழுகுமலை (Kalugumalai)</Text></View>
            <View style={styles.profRow}><Text style={styles.profLbl}>பயனர் நிலை / Role:</Text><Text style={styles.profVal}>{user.isSuperAdmin ? 'தலைமை நிர்வாகி' : (user.isAdmin ? 'நிர்வாகி (Admin)' : 'குடிமகன் (Resident)')}</Text></View>
          </View>
          <TouchableOpacity style={styles.logoutBtn} onPress={onLogout}><Ionicons name="log-out-outline" size={18} color="#e53935" /><Text style={styles.logoutTxt}>Log Out</Text></TouchableOpacity>
        </ScrollView>
      </SafeAreaView>
    </>
  );
}

function AdminDashboardScreen({ user }: any) {
  // RBAC Setup: Super Admin gets full metrics and user management. Regular Admin only manages posts/orders/categories.
  const isSuperAdmin = user?.isSuperAdmin === true || user?.phone === ADMIN_PHONE;
  const [activeTab, setActiveTab] = useState(isSuperAdmin ? 'METRICS' : 'ORDERS');
  
  const adminTabs = [];
  if (isSuperAdmin) adminTabs.push({ key: 'METRICS', label: 'Metrics' });
  adminTabs.push(
    { key: 'ORDERS', label: 'Orders' }, 
    { key: 'POSTS', label: 'Posts' }, 
    { key: 'CATEGORIES', label: 'Categories' }
  );
  if (isSuperAdmin) adminTabs.push({ key: 'USERS', label: 'Residents' });

  const [metrics, setMetrics] = useState<any>(null);
  const [orders, setOrders] = useState<any[]>([]);
  const [posts, setPosts] = useState<PostDto[]>([]);
  const [categories, setCategories] = useState<CategoryDto[]>([]);
  const [users, setUsers] = useState<UserProfileDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [showAddModal, setShowAddModal] = useState(false);
  const [productToEdit, setProductToEdit] = useState<PostDto | null>(null);
  const [newCatName, setNewCatName] = useState('');
  const [newCatTamil, setNewCatTamil] = useState('');
  const [newCatIcon, setNewCatIcon] = useState('');

  const fetchData = async () => {
    setLoading(true);
    try {
      const fetches: Promise<any>[] = [
        fetch(ENDPOINTS.GET_CATEGORIES),
        fetch(ENDPOINTS.GET_POSTS()),
        fetch(`${API_BASE_URL}/api/orders`)
      ];
      
      // Only fetch protected metrics and users if they have super admin rights
      if (isSuperAdmin) {
        fetches.push(fetch(`${API_BASE_URL}/admin/api/metrics`), fetch(`${API_BASE_URL}/admin/api/users`));
      }
      
      const responses = await Promise.all(fetches);
      
      if (responses[0].ok) setCategories(await responses[0].json());
      if (responses[1].ok) { const pData = await responses[1].json(); setPosts(Array.isArray(pData) ? pData : (pData.items || [])); }
      if (responses[2].ok) setOrders(await responses[2].json());
      
      if (isSuperAdmin && responses.length > 3) {
        if (responses[3].ok) setMetrics(await responses[3].json());
        if (responses[4].ok) setUsers(await responses[4].json());
      }
    } catch {} finally { setLoading(false); }
  };
  
  useEffect(() => { fetchData(); }, []);

  const handleVerifyOrder = async (orderId: string) => { try { await fetch(`${API_BASE_URL}/api/orders/${orderId}/verify`, { method: 'POST' }); fetchData(); } catch {} };
  const handleDeletePost = async (postId: string) => { try { await fetch(`${API_BASE_URL}/api/posts/${postId}`, { method: 'DELETE' }); fetchData(); } catch {} };
  const handleCreateCategory = async () => {
    if (!newCatName.trim()) return;
    try { await fetch(`${API_BASE_URL}/api/categories`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ name: newCatName.trim(), nameTamil: newCatTamil.trim(), icon: newCatIcon.trim() || '📁' }) }); setNewCatName(''); setNewCatTamil(''); setNewCatIcon(''); fetchData(); } catch {}
  };
  const handleDeleteCategory = async (catId: string) => { try { await fetch(`${API_BASE_URL}/api/categories/${catId}`, { method: 'DELETE' }); fetchData(); } catch {} };

  return (
    <SafeAreaView style={{ flex: 1, backgroundColor: '#f5f6f9' }}>
      <View style={styles.adminBar}>
        <Text style={styles.adminTitle}>{isSuperAdmin ? '👑 Super Admin Suite' : '🛡️ Admin Workspace'}</Text>
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.adminTabToggle}>
          {adminTabs.map(t => (
            <TouchableOpacity key={t.key} style={[styles.adminTabBtn, activeTab === t.key && styles.adminTabActive]} onPress={() => setActiveTab(t.key)}>
              <Text style={[styles.adminTabTxt, activeTab === t.key && styles.adminTabTxtActive]}>{t.label}</Text>
            </TouchableOpacity>
          ))}
        </ScrollView>
      </View>

      {loading ? (
        <View style={styles.center}><ActivityIndicator size="large" color="#512BD4" /></View>
      ) : activeTab === 'METRICS' && isSuperAdmin ? (
        <ScrollView contentContainerStyle={{ padding: 16 }}>
          <Text style={{ fontSize: 16, fontWeight: '800', color: '#1a1a2e', marginBottom: 12 }}>📊 System Overview & Metrics</Text>
          <View style={styles.metricGrid}>
            <View style={styles.metricCard}><Text style={styles.metricLbl}>Residents</Text><Text style={styles.metricVal}>{metrics?.totalUsers || 0}</Text></View>
            <View style={styles.metricCard}><Text style={styles.metricLbl}>Posts</Text><Text style={styles.metricVal}>{metrics?.totalPosts || 0}</Text></View>
            <View style={styles.metricCard}><Text style={styles.metricLbl}>Inquiries</Text><Text style={styles.metricVal}>{metrics?.totalOrders || 0}</Text></View>
            <View style={styles.metricCard}><Text style={styles.metricLbl}>Revenue</Text><Text style={[styles.metricVal, { color: '#2e7d32' }]}>{metrics?.totalRevenue || 0}</Text></View>
          </View>
          <TouchableOpacity style={styles.primaryBtn} onPress={fetchData}><Text style={styles.primaryBtnText}>🔄 Refresh Analytics</Text></TouchableOpacity>
        </ScrollView>
      ) : activeTab === 'ORDERS' ? (
        <FlatList data={orders} keyExtractor={(o, i) => o.id || i.toString()} refreshing={loading} onRefresh={fetchData} ListEmptyComponent={<View style={styles.emptyView}><Text style={styles.emptyTitle}>No orders yet</Text></View>} renderItem={({ item }) => (
          <View style={styles.orderCard}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}><Text style={styles.orderItem}>{item.itemName}</Text><Text style={styles.orderPrice}>₹{item.price}</Text></View>
            <Text style={styles.orderCustomer}>👤 {item.userName} ({item.userPhone})</Text>
            {item.utrNumber ? <View style={styles.utrTag}><Text style={styles.utrTagText}>UTR: {item.utrNumber}</Text></View> : null}
            <View style={styles.orderBtnRow}>
              <TouchableOpacity style={styles.chatBtn} onPress={() => Linking.openURL(`https://wa.me/91${(item.userPhone || '').replace(/[^0-9]/g, '')}`)}><Ionicons name="logo-whatsapp" size={14} color="#fff" /><Text style={styles.chatBtnTxt}>Chat</Text></TouchableOpacity>
              {item.status !== 'Completed' ? <TouchableOpacity style={styles.verifyBtn} onPress={() => handleVerifyOrder(item.id)}><Ionicons name="checkmark-circle" size={14} color="#fff" /><Text style={styles.verifyBtnTxt}>Verify UPI</Text></TouchableOpacity> : <Text style={styles.verifiedTxt}>✅ Verified</Text>}
            </View>
          </View>
        )} />
      ) : activeTab === 'POSTS' ? (
        <View style={{ flex: 1 }}>
          <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', paddingHorizontal: 14, paddingVertical: 10, backgroundColor: '#fff', borderBottomWidth: 1, borderBottomColor: '#eee' }}>
            <Text style={{ fontSize: 14, fontWeight: '800', color: '#1a1a2e' }}>Catalog Items ({posts.length})</Text>
            <TouchableOpacity onPress={() => setShowAddModal(true)} style={{ flexDirection: 'row', alignItems: 'center', backgroundColor: '#512BD4', paddingHorizontal: 12, paddingVertical: 6, borderRadius: 16 }}>
              <Ionicons name="add" size={16} color="#fff" /><Text style={{ color: '#fff', fontWeight: '700', fontSize: 12, marginLeft: 4 }}>+ Add Product</Text>
            </TouchableOpacity>
          </View>
          <FlatList data={posts} keyExtractor={(p, i) => p.id || i.toString()} refreshing={loading} onRefresh={fetchData} ListEmptyComponent={<View style={styles.emptyView}><Text style={styles.emptyTitle}>No posts available</Text></View>} renderItem={({ item }) => {
            const mediaUri = getPostImageUri(item);
            return (
              <View style={styles.orderCard}>
                <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
                  {mediaUri ? (item.mediaType === 'video' || mediaUri.endsWith('.mp4') ? <View style={{ width: 50, height: 50, borderRadius: 6, backgroundColor: '#e0e7ff', justifyContent: 'center', alignItems: 'center' }}><Ionicons name="videocam" size={24} color="#512BD4" /></View> : <Image source={{ uri: mediaUri }} style={{ width: 50, height: 50, borderRadius: 6, backgroundColor: '#eee' }} />) : <View style={{ width: 50, height: 50, borderRadius: 6, backgroundColor: '#eee', justifyContent: 'center', alignItems: 'center' }}><Ionicons name="image-outline" size={20} color="#999" /></View>}
                  <View style={{ flex: 1 }}><Text style={{ fontWeight: '800', fontSize: 14 }}>{item.title}</Text><Text style={{ fontSize: 12, color: '#666' }}>{item.category || 'General'} • {item.items?.[0] ? `₹${item.items[0].price}` : 'Post'}</Text></View>
                  <View style={{ flexDirection: 'row', gap: 16, alignItems: 'center' }}>
                    <TouchableOpacity onPress={() => { setProductToEdit(item); setShowAddModal(true); }}><Ionicons name="pencil" size={20} color="#512BD4" /></TouchableOpacity>
                    <TouchableOpacity onPress={() => handleDeletePost(item.id!)}><Ionicons name="trash-outline" size={20} color="#e53935" /></TouchableOpacity>
                  </View>
                </View>
              </View>
            );
          }} />
          <AddProductModal visible={showAddModal} onClose={() => { setShowAddModal(false); setProductToEdit(null); }} onSuccess={() => { setProductToEdit(null); fetchData(); }} productToEdit={productToEdit} />
        </View>
      ) : activeTab === 'CATEGORIES' ? (
        <ScrollView contentContainerStyle={{ padding: 16 }}>
          <Text style={{ fontSize: 16, fontWeight: '800', marginBottom: 10 }}>🗂️ Add New Category</Text>
          <TextInput style={styles.input} placeholder="Category Name (e.g. Books)" value={newCatName} onChangeText={setNewCatName} />
          <TextInput style={styles.input} placeholder="Tamil Name (e.g. புத்தகங்கள்)" value={newCatTamil} onChangeText={setNewCatTamil} />
          <TextInput style={styles.input} placeholder="Emoji Icon (e.g. 📚)" value={newCatIcon} onChangeText={setNewCatIcon} maxLength={2} />
          <TouchableOpacity style={styles.primaryBtn} onPress={handleCreateCategory}><Text style={styles.primaryBtnText}>Add Category</Text></TouchableOpacity>
          <Text style={{ fontSize: 16, fontWeight: '800', marginTop: 20, marginBottom: 10 }}>Existing Categories</Text>
          {categories.map(c => (
            <View key={c.id} style={[styles.orderCard, { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }]}>
              <Text style={{ fontSize: 15, fontWeight: '700' }}>{c.icon} {c.name} ({c.nameTamil})</Text>
              <TouchableOpacity onPress={() => handleDeleteCategory(c.id)}><Ionicons name="trash-outline" size={18} color="#e53935" /></TouchableOpacity>
            </View>
          ))}
        </ScrollView>
      ) : activeTab === 'USERS' && isSuperAdmin ? (
        <FlatList data={users} keyExtractor={(u, i) => u.id || i.toString()} refreshing={loading} onRefresh={fetchData} ListEmptyComponent={<View style={styles.emptyView}><Text style={styles.emptyTitle}>No residents found</Text></View>} renderItem={({ item }) => (
          <View style={styles.orderCard}>
            <Text style={{ fontWeight: '800', fontSize: 15 }}>{item.name}</Text>
            <Text style={{ color: '#555', fontSize: 13 }}>📞 {item.phone} • 📍 {item.location}</Text>
            <Text style={{ color: '#512BD4', fontWeight: '700', fontSize: 12, marginTop: 2 }}>{item.isAdmin ? '👑 Admin' : 'Resident'}</Text>
          </View>
        )} />
      ) : null}
    </SafeAreaView>
  );
}

const Tab = createBottomTabNavigator();

function AuthScreen({ onLogin }: { onLogin: (user: UserProfileDto) => void }) {
  const [step, setStep] = useState(1);
  const [name, setName] = useState('');
  const [phone, setPhone] = useState('');
  const [otp, setOtp] = useState('');
  const [loading, setLoading] = useState(false);

  const requestOtp = async () => {
    if (!name.trim() || phone.length < 10) return Platform.OS === 'web' ? window.alert('Invalid details') : Alert.alert('Error', 'Invalid details');
    setLoading(true);
    try {
      const res = await fetch(`${API_BASE_URL.replace(/\/$/, '')}/api/users/request-otp`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ phone: phone.trim(), name: name.trim() }) });
      if (res.ok) setStep(2); else throw new Error('Failed to send OTP');
    } catch (e: any) { Platform.OS === 'web' ? window.alert(e.message) : Alert.alert('Error', e.message); } finally { setLoading(false); }
  };

  const verifyOtp = async () => {
    if (otp.length < 4) return;
    setLoading(true);
    try {
      const res = await fetch(`${API_BASE_URL.replace(/\/$/, '')}/api/users/verify-otp`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ phone: phone.trim(), otpCode: otp.trim() }) });
      const data = await res.json();
      if (res.ok && data.user) onLogin(data.user); else throw new Error(data.message || 'Invalid OTP');
    } catch (e: any) { Platform.OS === 'web' ? window.alert(e.message) : Alert.alert('Error', e.message); } finally { setLoading(false); }
  };

  return (
    <SafeAreaView style={styles.authOverlay}>
      <View style={styles.authContainer}>
        <View style={styles.authHeader}><Text style={styles.brandTitle}>நம்ம கழுகுமலை</Text><Text style={styles.brandSub}>Namma Kalugumalai</Text></View>
        <View style={styles.cardAuth}>
          <Text style={styles.formTitle}>{step === 1 ? 'Log In / Sign Up' : 'Verify OTP'}</Text>
          <Text style={styles.formSub}>{step === 1 ? 'Enter your details to continue' : `Sent to ${phone}`}</Text>
          {step === 1 ? (
            <View>
              <Text style={styles.label}>Full Name</Text><TextInput style={styles.input} placeholder="Enter your name" value={name} onChangeText={setName} />
              <Text style={styles.label}>Mobile Number</Text><TextInput style={styles.input} placeholder="10-digit number" value={phone} onChangeText={setPhone} keyboardType="phone-pad" maxLength={10} />
              <TouchableOpacity style={styles.primaryBtn} onPress={requestOtp} disabled={loading}>{loading ? <ActivityIndicator color="#fff" /> : <Text style={styles.primaryBtnText}>Get OTP</Text>}</TouchableOpacity>
            </View>
          ) : (
            <View>
              <Text style={styles.label}>Enter OTP</Text><TextInput style={[styles.input, styles.otpInput]} placeholder="XXXX" value={otp} onChangeText={setOtp} keyboardType="number-pad" maxLength={6} />
              <TouchableOpacity style={styles.primaryBtn} onPress={verifyOtp} disabled={loading}>{loading ? <ActivityIndicator color="#fff" /> : <Text style={styles.primaryBtnText}>Verify & Proceed</Text>}</TouchableOpacity>
              <TouchableOpacity style={styles.textBtn} onPress={() => setStep(1)}><Text style={styles.textBtnLabel}>Change Phone Number</Text></TouchableOpacity>
            </View>
          )}
        </View>
      </View>
    </SafeAreaView>
  );
}

export default function App() {
  const [isLoadingSession, setIsLoadingSession] = useState(true);
  const [currentUser, setCurrentUser] = useState<UserProfileDto | null>(null);
  const [showAuthModal, setShowAuthModal] = useState(false);

  useEffect(() => {
    getUserSession().then(session => { if (session) setCurrentUser(session); }).catch(() => {}).finally(() => setIsLoadingSession(false));
  }, []);

  return (
    <SafeAreaProvider>
      {isLoadingSession ? <SplashScreen /> : (
        <NavigationContainer>
          <Tab.Navigator screenOptions={({ route }) => ({ tabBarIcon: ({ color, size }) => { let icon: keyof typeof Ionicons.glyphMap = 'grid-outline'; if (route.name === 'Feed') icon = 'grid-outline'; else if (route.name === 'AdminDashboard') icon = 'shield-checkmark-outline'; else if (route.name === 'Profile') icon = 'person-outline'; return <Ionicons name={icon} size={size} color={color} />; }, tabBarActiveTintColor: '#512BD4', tabBarInactiveTintColor: '#888', headerShown: false })}>
            <Tab.Screen name="Feed" options={{ title: 'Explore & Shop' }}>{() => <FeedScreen user={currentUser} onRequireAuth={() => setShowAuthModal(true)} />}</Tab.Screen>
            {currentUser?.isAdmin ? <Tab.Screen name="AdminDashboard" options={{ title: 'Admin Suite' }}>{() => <AdminDashboardScreen user={currentUser} />}</Tab.Screen> : null}
            <Tab.Screen name="Profile" options={{ title: 'My Profile' }}>{() => <ProfileScreen user={currentUser} onLogout={async () => { await clearUserSession(); setCurrentUser(null); }} onLoginPrompt={() => setShowAuthModal(true)} />}</Tab.Screen>
          </Tab.Navigator>
        </NavigationContainer>
      )}
      <Modal visible={showAuthModal} animationType="slide" transparent={false} onRequestClose={() => setShowAuthModal(false)}>
        <SafeAreaView style={{ flex: 1, backgroundColor: '#f5f6f9' }}>
          <TouchableOpacity style={{ position: 'absolute', top: Platform.OS === 'web' ? 20 : 50, right: 20, zIndex: 999, backgroundColor: '#fff', borderRadius: 20, padding: 2, elevation: 4 }} onPress={() => setShowAuthModal(false)}><Ionicons name="close-circle" size={36} color="#94a3b8" /></TouchableOpacity>
          <AuthScreen onLogin={async (u) => { if (typeof saveUserSession === 'function') await saveUserSession(u); setCurrentUser(u); setShowAuthModal(false); }} />
        </SafeAreaView>
      </Modal>
    </SafeAreaProvider>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: '#f5f6f9' },
  center: { flex: 1, justifyContent: 'center', alignItems: 'center' },
  emptyView: { padding: 40, alignItems: 'center', justifyContent: 'center' },
  emptyTitle: { fontSize: 17, fontWeight: '800', color: '#334155' },
  emptySub: { fontSize: 13, color: '#64748b', textAlign: 'center', marginTop: 4 },
  splashContainer: { flex: 1, backgroundColor: '#ffffff', justifyContent: 'center', alignItems: 'center' },
  splashLoadingBox: { position: 'absolute', bottom: 60, alignSelf: 'center', alignItems: 'center', backgroundColor: 'rgba(255,255,255,0.95)', paddingVertical: 12, paddingHorizontal: 24, borderRadius: 24, elevation: 5 },
  splashLoadingText: { color: '#512BD4', fontSize: 13, fontWeight: '700', marginTop: 6 },
  authOverlay: { flex: 1, backgroundColor: 'rgba(255,255,255,0.92)' },
  authContainer: { padding: 24, justifyContent: 'center', flexGrow: 1, ...(Platform.OS === 'web' ? { maxWidth: 480, alignSelf: 'center', width: '100%' } : {}) },
  authHeader: { alignItems: 'center', marginBottom: 20 },
  brandTitle: { fontSize: 30, fontWeight: '900', color: '#1a1a2e' },
  brandSub: { fontSize: 13, color: '#512BD4', fontWeight: '700', marginTop: 4 },
  cardAuth: { backgroundColor: '#ffffff', borderRadius: 14, padding: 20, borderWidth: 1, borderColor: '#e2e8f0', elevation: 3 },
  formTitle: { fontSize: 18, fontWeight: '800', color: '#222' },
  formSub: { fontSize: 13, color: '#666', marginBottom: 14 },
  label: { fontSize: 13, fontWeight: '600', color: '#444', marginBottom: 6 },
  input: { backgroundColor: '#f8fafc', borderWidth: 1, borderColor: '#cbd5e1', borderRadius: 8, padding: 12, fontSize: 14, marginBottom: 14, color: '#1e293b' },
  otpInput: { letterSpacing: 8, fontSize: 20, textAlign: 'center', fontWeight: '800' },
  primaryBtn: { backgroundColor: '#512BD4', padding: 14, borderRadius: 8, alignItems: 'center' },
  primaryBtnText: { color: '#fff', fontWeight: '700', fontSize: 15 },
  textBtn: { marginTop: 12, alignItems: 'center' },
  textBtnLabel: { color: '#512BD4', fontWeight: '600' },
  topBar: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', padding: 14, backgroundColor: '#fff', borderBottomWidth: 1, borderBottomColor: '#eee' },
  topTamil: { fontSize: 12, color: '#888', fontWeight: '600' },
  topName: { fontSize: 17, fontWeight: '800', color: '#1a1a2e' },
  badge: { backgroundColor: '#f0eef9', paddingHorizontal: 10, paddingVertical: 4, borderRadius: 12 },
  badgeText: { fontSize: 12, color: '#512BD4', fontWeight: '700' },
  searchWrap: { flexDirection: 'row', alignItems: 'center', backgroundColor: '#f0f2f5', margin: 12, borderRadius: 10, paddingHorizontal: 12, height: 42 },
  searchInp: { flex: 1, fontSize: 14 },
  catBarContent: { paddingHorizontal: 14, paddingVertical: 12 },
  catItem: { alignItems: 'center', marginRight: 16, width: 62 },
  catCircle: { width: 50, height: 50, borderRadius: 25, backgroundColor: '#f0eef9', justifyContent: 'center', alignItems: 'center', marginBottom: 6, overflow: 'hidden' },
  catCircleActive: { backgroundColor: '#512BD4' },
  catEmoji: { fontSize: 22 },
  catLabel: { fontSize: 11, color: '#555', fontWeight: '600', textAlign: 'center' },
  catLabelActive: { color: '#512BD4', fontWeight: '800' },
  pillsRow: { paddingVertical: 8, backgroundColor: '#fff', borderBottomWidth: 1, borderBottomColor: '#eee' },
  pill: { paddingVertical: 6, paddingHorizontal: 12, borderRadius: 16, backgroundColor: '#f0f2f5', marginRight: 8 },
  pillActive: { backgroundColor: '#512BD4' },
  pillText: { fontSize: 12, color: '#555', fontWeight: '600' },
  pillTextActive: { color: '#fff', fontWeight: '700' },
  postCard: { backgroundColor: '#fff', marginHorizontal: 14, marginVertical: 8, borderRadius: 12, overflow: 'hidden', borderWidth: 1, borderColor: '#e8e8e8', ...(Platform.OS === 'web' ? { maxWidth: 600, alignSelf: 'center', width: '100%' } : {}) },
  categoryBadge: { position: 'absolute', top: 10, left: 10, backgroundColor: 'rgba(0,0,0,0.75)', paddingVertical: 3, paddingHorizontal: 8, borderRadius: 6, zIndex: 10 },
  categoryBadgeText: { color: '#fff', fontSize: 11, fontWeight: '700' },
  mediaWrapper: { position: 'relative', width: '100%', height: 230, backgroundColor: '#000' },
  postMedia: { width: '100%', height: 230, backgroundColor: '#f0f2f5' },
  videoBadge: { position: 'absolute', bottom: 10, right: 10, backgroundColor: 'rgba(0,0,0,0.65)', flexDirection: 'row', alignItems: 'center', gap: 4, paddingHorizontal: 8, paddingVertical: 4, borderRadius: 6 },
  videoBadgeText: { color: '#fff', fontSize: 11, fontWeight: '700' },
  noImg: { width: '100%', height: 110, backgroundColor: '#f0f2f5', justifyContent: 'center', alignItems: 'center' },
  postDetails: { padding: 12 },
  postTitle: { fontSize: 16, fontWeight: '800', color: '#222' },
  postTamil: { fontSize: 13, color: '#666' },
  priceTag: { backgroundColor: '#e8f5e9', paddingHorizontal: 8, paddingVertical: 4, borderRadius: 6 },
  priceTagText: { color: '#2e7d32', fontWeight: '800', fontSize: 14 },
  upiAvailTag: { flexDirection: 'row', alignItems: 'center', backgroundColor: '#f0eef9', paddingVertical: 4, paddingHorizontal: 8, borderRadius: 6, marginTop: 6, alignSelf: 'flex-start' },
  upiAvailText: { color: '#512BD4', fontWeight: '700', fontSize: 11, marginLeft: 4 },
  cardActions: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', paddingHorizontal: 12, paddingVertical: 8, borderTopWidth: 1, borderTopColor: '#f0f0f0' },
  actionBtn: { flexDirection: 'row', alignItems: 'center', padding: 4 },
  actionTxt: { fontSize: 13, color: '#555', marginLeft: 4 },
  buyBtn: { flexDirection: 'row', alignItems: 'center', backgroundColor: '#512BD4', paddingVertical: 6, paddingHorizontal: 12, borderRadius: 16 },
  buyBtnTxt: { color: '#fff', fontWeight: '700', fontSize: 12, marginLeft: 4 },
  detailHeader: { flexDirection: 'row', alignItems: 'center', padding: 14, borderBottomWidth: 1, borderBottomColor: '#eee' },
  detailHeadTitle: { fontSize: 16, fontWeight: '800', marginLeft: 10, flex: 1 },
  detailHero: { width: '100%', height: 280, backgroundColor: '#000' },
  detailMainTitle: { fontSize: 20, fontWeight: '900', color: '#1a1a2e' },
  detailMainTamil: { fontSize: 15, color: '#666', marginTop: 2 },
  detailProdCard: { backgroundColor: '#fcfcfc', borderWidth: 1, borderColor: '#e2e8f0', borderRadius: 10, padding: 14, marginVertical: 12 },
  prodName: { fontSize: 17, fontWeight: '800', color: '#222' },
  prodPrice: { fontSize: 20, fontWeight: '900', color: '#2e7d32' },
  sizeRow: { flexDirection: 'row', alignItems: 'center', marginTop: 8 },
  sizeLbl: { fontSize: 12, color: '#555', fontWeight: '700' },
  sizeBox: { backgroundColor: '#f0f2f5', paddingHorizontal: 10, paddingVertical: 4, borderRadius: 6, marginRight: 6 },
  sizeBoxActive: { backgroundColor: '#512BD4' },
  sizeTxt: { fontSize: 12, color: '#333' },
  sizeTxtActive: { color: '#fff', fontWeight: '700' },
  payUpiBtn: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', backgroundColor: '#512BD4', paddingVertical: 12, borderRadius: 8, marginTop: 12 },
  payUpiTxt: { color: '#fff', fontWeight: '800', fontSize: 14, marginLeft: 6 },
  waBtn: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', backgroundColor: '#25D366', paddingVertical: 10, borderRadius: 8, marginTop: 8 },
  waBtnTxt: { color: '#fff', fontWeight: '700', fontSize: 13, marginLeft: 6 },
  descCard: { paddingVertical: 10, borderTopWidth: 1, borderBottomWidth: 1, borderColor: '#eee', marginVertical: 10 },
  descHead: { fontSize: 14, fontWeight: '800', color: '#222', marginBottom: 4 },
  descBody: { fontSize: 13, color: '#555', lineHeight: 18 },
  modalOverlay: { flex: 1, backgroundColor: 'rgba(0,0,0,0.6)', justifyContent: 'center', alignItems: 'center', padding: 20 },
  utrBox: { backgroundColor: '#fff', borderRadius: 14, padding: 20, width: '100%', maxWidth: 400 },
  utrTitle: { fontSize: 18, fontWeight: '800', textAlign: 'center' },
  utrSub: { fontSize: 12, color: '#666', textAlign: 'center', marginTop: 4, lineHeight: 16 },
  utrInp: { backgroundColor: '#f4f6f9', borderWidth: 1, borderColor: '#ddd', borderRadius: 8, padding: 12, fontSize: 15, letterSpacing: 2, textAlign: 'center', fontWeight: '700', marginVertical: 14 },
  submitUtrBtn: { backgroundColor: '#2e7d32', paddingVertical: 12, borderRadius: 8, alignItems: 'center' },
  submitUtrTxt: { color: '#fff', fontWeight: '800', fontSize: 14 },
  adminBar: { backgroundColor: '#fff', borderBottomWidth: 1, borderBottomColor: '#eee', padding: 12 },
  adminTitle: { fontSize: 18, fontWeight: '800', color: '#1a1a2e', marginBottom: 8 },
  adminTabToggle: { gap: 6, paddingVertical: 4 },
  adminTabBtn: { paddingVertical: 6, paddingHorizontal: 14, backgroundColor: '#f0f0f4', borderRadius: 16, height: 32, justifyContent: 'center', alignItems: 'center' },
  adminTabActive: { backgroundColor: '#512BD4' },
  adminTabTxt: { fontSize: 12, fontWeight: '600', color: '#555' },
  adminTabTxtActive: { color: '#fff', fontWeight: '800' },
  metricGrid: { flexDirection: 'row', flexWrap: 'wrap', gap: 12, marginBottom: 16 },
  metricCard: { backgroundColor: '#fff', width: '48%', padding: 14, borderRadius: 12, borderWidth: 1, borderColor: '#e2e8f0' },
  metricLbl: { fontSize: 12, color: '#666', fontWeight: '600' },
  metricVal: { fontSize: 20, fontWeight: '900', color: '#1a1a2e', marginTop: 4 },
  orderCard: { backgroundColor: '#fff', marginHorizontal: 14, marginVertical: 6, borderRadius: 10, padding: 12, borderWidth: 1, borderColor: '#e0e0e0' },
  orderItem: { fontSize: 15, fontWeight: '700' },
  orderPrice: { fontSize: 14, color: '#2e7d32', fontWeight: '700' },
  orderCustomer: { fontSize: 13, color: '#555', marginTop: 2 },
  utrTag: { backgroundColor: '#e0f2fe', padding: 4, borderRadius: 4, marginVertical: 4, alignSelf: 'flex-start' },
  utrTagText: { color: '#0369a1', fontWeight: '700', fontSize: 11 },
  orderBtnRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', marginTop: 8 },
  chatBtn: { flexDirection: 'row', alignItems: 'center', backgroundColor: '#25D366', paddingVertical: 5, paddingHorizontal: 10, borderRadius: 6 },
  chatBtnTxt: { color: '#fff', fontSize: 11, fontWeight: '700', marginLeft: 4 },
  verifyBtn: { flexDirection: 'row', alignItems: 'center', backgroundColor: '#512BD4', paddingVertical: 5, paddingHorizontal: 10, borderRadius: 6 },
  verifyBtnTxt: { color: '#fff', fontSize: 11, fontWeight: '700', marginLeft: 4 },
  verifiedTxt: { color: '#2e7d32', fontWeight: '800', fontSize: 12 },
  profileOverlay: { flex: 1, backgroundColor: 'rgba(255,255,255,0.92)' },
  profileBody: { padding: 20, alignItems: 'center' },
  avatarWrap: { alignItems: 'center', marginVertical: 14 },
  avatarImg: { width: 90, height: 90, borderRadius: 45, marginBottom: 8, borderWidth: 2, borderColor: '#512BD4' },
  profileName: { fontSize: 20, fontWeight: '900', color: '#1a1a2e' },
  profilePhone: { color: '#555', fontWeight: '600' },
  profileLoc: { color: '#777', marginTop: 2 },
  adminTag: { backgroundColor: '#f0eef9', paddingHorizontal: 10, paddingVertical: 4, borderRadius: 10, marginTop: 8 },
  adminTagTxt: { color: '#512BD4', fontWeight: '700', fontSize: 12 },
  profileCard: { backgroundColor: '#ffffff', borderRadius: 12, padding: 14, width: '100%', maxWidth: 400, marginVertical: 14, borderWidth: 1, borderColor: '#e2e8f0', elevation: 2 },
  profRow: { flexDirection: 'row', justifyContent: 'space-between', paddingVertical: 6, borderBottomWidth: 1, borderBottomColor: '#f0f0f0' },
  profLbl: { fontWeight: '700', color: '#555', fontSize: 12 },
  profVal: { color: '#1a1a2e', fontWeight: '800', fontSize: 12 },
  logoutBtn: { flexDirection: 'row', justifyContent: 'center', alignItems: 'center', marginTop: 20, padding: 10, borderWidth: 1, borderColor: '#e53935', borderRadius: 8, width: 180, backgroundColor: '#fff' },
  logoutTxt: { color: '#e53935', fontWeight: '700', marginLeft: 6 },
});