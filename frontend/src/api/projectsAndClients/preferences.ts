import { getJson, putJson, type ApiResult } from '../client'

export interface UserPreferences {
  lastSelectedClientId: string | null
}

export interface UpdateUserPreferencesRequest {
  lastSelectedClientId?: string | null
}

export function getUserPreferences(token: string): Promise<ApiResult<UserPreferences>> {
  return getJson<UserPreferences>('/api/v1/user/preferences', token)
}

export function updateUserPreferences(
  token: string,
  req: UpdateUserPreferencesRequest,
): Promise<ApiResult<UserPreferences>> {
  return putJson<UserPreferences>('/api/v1/user/preferences', req, token)
}
