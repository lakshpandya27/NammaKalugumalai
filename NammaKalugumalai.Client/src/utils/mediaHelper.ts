export const getValidImageUrl = (url?: string | null) => {
  if (!url) return null;
  if (url.startsWith('http://') || url.startsWith('https://')) return url;
  
  const cleanPath = url.startsWith('/') ? url : `/${url}`;
  return `https://namma-kalugumalai-api.onrender.com${cleanPath}`;
};