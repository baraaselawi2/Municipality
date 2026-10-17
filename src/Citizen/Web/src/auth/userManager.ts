import { UserManager, WebStorageStateStore } from 'oidc-client-ts'
import { config } from '../config'

export const CALLBACK_PATH = '/authentication/callback'

export const userManager = new UserManager({
  authority: config.apiOrigin,
  client_id: config.clientId,
  redirect_uri: `${window.location.origin}${CALLBACK_PATH}`,
  response_mode: 'query',
  scope: config.scope,
  userStore: new WebStorageStateStore({ store: window.sessionStorage }),
})
