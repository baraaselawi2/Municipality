import { reactive } from 'vue'
import { ApiError, request } from '../api/http'
import { config } from '../config'
import { userManager } from './userManager'

interface ApplicationConfiguration {
  auth?: { isAuthenticated?: boolean; grantedPolicies?: Record<string, boolean> }
  currentUser?: { userName?: string; name?: string; email?: string; roles?: string[] }
}

const state = reactive({
  ready: false,
  redirecting: false,
  error: '',
  apiReachable: false,
  isAuthenticated: false,
  grantedPolicies: [] as string[],
  grantedPolicyCount: 0,
  profile: null as ApplicationConfiguration['currentUser'] | null,
})

export const session = state

export async function loadApplicationConfiguration(): Promise<void> {
  const user = await userManager.getUser()
  state.isAuthenticated = Boolean(user && !user.expired)

  try {
    const body = await request<ApplicationConfiguration>('/api/abp/application-configuration')
    state.apiReachable = true
    state.profile = body.currentUser ?? null
    const policies = Object.keys(body.auth?.grantedPolicies ?? {})
    state.grantedPolicyCount = policies.length
    state.grantedPolicies = policies
      .filter((permission) => permission.startsWith(config.permissionGroup))
      .sort()
    state.error = ''
  } catch (error) {
    state.apiReachable = false
    state.error =
      error instanceof ApiError
        ? `API responded with ${error.status}: ${error.message}`
        : `Cannot reach the API at ${config.apiOrigin}. Is Municipality.HttpApi.Host running?`
  } finally {
    state.ready = true
  }
}

export async function initialize(): Promise<void> {
  if (state.ready) return
  await loadApplicationConfiguration()
}

export async function signIn(): Promise<void> {
  if (state.redirecting) return
  state.redirecting = true
  try {
    await userManager.signinRedirect()
  } catch (error) {
    state.redirecting = false
    state.error = error instanceof Error ? error.message : 'Sign-in could not be started'
  }
}

export async function completeSignIn(): Promise<void> {
  try {
    await userManager.signinRedirectCallback(window.location.search)
  } catch {
    state.error = 'The sign-in response could not be completed. Start again from the sign-in button.'
  }
  await loadApplicationConfiguration()
}

export async function signOut(): Promise<void> {
  await userManager.removeUser()
  await userManager.signoutRedirect({ post_logout_redirect_uri: `${window.location.origin}/` })
}
