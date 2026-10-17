const trim = (value: string) => value.replace(/\/+$/, '')

export const config = {
  appName: 'Municipality Administration',
  apiOrigin: trim(import.meta.env.VITE_API_ORIGIN ?? 'https://localhost:44387'),
  clientId: import.meta.env.VITE_OIDC_CLIENT_ID ?? 'Municipality_Admin_Web',
  scope: 'Municipality email profile roles',
  permissionGroup: 'MunicipalityAdmin',
}
