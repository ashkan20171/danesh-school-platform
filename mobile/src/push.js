import { Platform } from 'react-native';
import Constants from 'expo-constants';
import * as Device from 'expo-device';
import * as Notifications from 'expo-notifications';
import { apiRequest } from './api';

Notifications.setNotificationHandler({
  handleNotification: async () => ({ shouldShowAlert: true, shouldPlaySound: true, shouldSetBadge: true, shouldShowBanner: true, shouldShowList: true })
});

export async function registerForPushNotifications() {
  if (!Device.isDevice) return { registered: false, reason: 'physical-device-required' };
  const projectId = Constants.easConfig?.projectId || Constants.expoConfig?.extra?.eas?.projectId;
  if (!projectId || projectId === 'REPLACE_WITH_EAS_PROJECT_ID') return { registered: false, reason: 'eas-project-id-missing' };
  let permission = await Notifications.getPermissionsAsync();
  if (!permission.granted) permission = await Notifications.requestPermissionsAsync();
  if (!permission.granted) return { registered: false, reason: 'permission-denied' };
  if (Platform.OS === 'android') {
    await Notifications.setNotificationChannelAsync('school-updates', {
      name: 'School updates', importance: Notifications.AndroidImportance.HIGH, vibrationPattern: [0, 250, 250, 250]
    });
  }
  const result = await Notifications.getExpoPushTokenAsync({ projectId });
  await apiRequest('/mobile/devices', {
    method: 'PUT', body: JSON.stringify({ expoPushToken: result.data, platform: Platform.OS, deviceName: Device.modelName || 'Mobile device' })
  });
  return { registered: true, token: result.data };
}
export async function revokePushToken(token) {
  if (!token) return;
  await apiRequest(`/mobile/devices?expoPushToken=${encodeURIComponent(token)}`, { method: 'DELETE' });
}
