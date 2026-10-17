import { config } from '../config'
import { userManager } from '../auth/userManager'

export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly code?: string,
  ) {
    super(message)
    this.name = 'ApiError'
  }
}

interface AbpProblemDetails {
  error?: { code?: string; message?: string }
}

export async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const user = await userManager.getUser()
  const headers = new Headers(init.headers)
  headers.set('Accept', 'application/json')
  if (init.body) headers.set('Content-Type', 'application/json')
  if (user && !user.expired && user.access_token) {
    headers.set('Authorization', `Bearer ${user.access_token}`)
  }

  const response = await fetch(`${config.apiOrigin}${path}`, {
    ...init,
    headers,
    credentials: 'omit',
  })

  if (!response.ok) {
    let problem: AbpProblemDetails | null = null
    try {
      problem = (await response.json()) as AbpProblemDetails
    } catch {
      problem = null
    }
    throw new ApiError(
      response.status,
      problem?.error?.message ?? `Request to ${path} failed with status ${response.status}`,
      problem?.error?.code,
    )
  }

  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}
