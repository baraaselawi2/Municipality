const trim = (value: string) => value.replace(/\/+$/, '')

export const config = {
  appName: 'Citizen Issue Reporting',
  apiOrigin: trim(import.meta.env.VITE_API_ORIGIN ?? 'https://localhost:44387'),
  clientId: import.meta.env.VITE_OIDC_CLIENT_ID ?? 'Municipality_Citizen_Web',
  scope: 'Municipality email profile roles',
  permissionGroup: 'MunicipalityCitizen',
}
