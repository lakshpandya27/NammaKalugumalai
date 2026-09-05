export interface CommentDto {
  id: string;
  userId: string;
  userName: string;
  userAvatar?: string;
  text: string;
  createdAt: string;
}

export interface TaggedItemDto {
  name: string;
  nameTamil?: string;
  price: number;
  originalPrice?: number;
  purchaseType?: number;
  sizes?: string[];
}

export interface PostDto {
  id?: string;
  title: string;
  titleTamil?: string;
  category?: string;
  categoryId?: string;
  caption?: string;
  mediaUrl: string;
  createdAt?: string;
  items?: TaggedItemDto[];
  likedByUserIds?: string[];
  comments?: CommentDto[];
}

export interface UserProfileDto {
  id: string;
  name: string;
  phone: string;
  location: string;
  avatarUrl: string;
}

export interface OrderInquiryDto {
  id?: string;
  postId: string;
  itemName: string;
  price: number;
  selectedSize?: string;
  userId: string;
  userName: string;
  userPhone: string;
  streetAddress?: string;
  landmark?: string;
  city?: string;
  pincode?: string;
  alternatePhone?: string;
}
