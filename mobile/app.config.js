export default ({ config }) => ({
  ...config,
  extra: {
    ...config.extra,
    apiBaseUrl: process.env.EXPO_PUBLIC_API_BASE_URL || config.extra?.apiBaseUrl || 'https://localhost:7001/api',
    eas: { ...config.extra?.eas, projectId: process.env.EAS_PROJECT_ID || config.extra?.eas?.projectId }
  }
});
