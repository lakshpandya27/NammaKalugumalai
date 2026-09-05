import * as Location from 'expo-location';

export interface GreetingInfo {
  greeting: string;
  locationLabel: string;
}

export const getDynamicGreeting = async (userName?: string | null): Promise<GreetingInfo> => {
  // 1. Determine title / name
  let title = 'வணக்கம் Friend!';
  if (userName && userName.trim().length > 0) {
    title = `வணக்கம் ${userName.trim()}!`;
  }

  // 2. Determine location dynamically
  let locationLabel = 'Tamil Nadu';

  try {
    const { status } = await Location.requestForegroundPermissionsAsync();
    if (status === 'granted') {
      const position = await Location.getCurrentPositionAsync({
        accuracy: Location.Accuracy.Balanced,
      });

      const [place] = await Location.reverseGeocodeAsync({
        latitude: position.coords.latitude,
        longitude: position.coords.longitude,
      });

      const detected = place?.district || place?.city || place?.subregion || place?.region;
      if (detected) {
        locationLabel = detected;
      }
    }
  } catch (err) {
    // Graceful fallback if user denies location permission or GPS is off
    console.log('Location detection skipped:', err);
  }

  return {
    greeting: title,
    locationLabel,
  };
};