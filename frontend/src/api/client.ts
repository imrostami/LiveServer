import type { FileListResponse, FolderResponse, ServerInfo, ServerStatus } from '../types'

const ApiBase = '/__management/api'

async function getJson<T>(path: string): Promise<T> {
  const response = await fetch(ApiBase + path)
  if (!response.ok) {
    throw new Error('Request failed with status ' + response.status)
  }
  return response.json() as Promise<T>
}

export function getStatus(): Promise<ServerStatus> {
  return getJson<ServerStatus>('/status')
}

export function getInfo(): Promise<ServerInfo> {
  return getJson<ServerInfo>('/info')
}

export function getFiles(path: string): Promise<FileListResponse> {
  return getJson<FileListResponse>('/files?path=' + encodeURIComponent(path))
}

export function getDownloadUrl(path: string): string {
  return ApiBase + '/download?path=' + encodeURIComponent(path)
}

export const metricsStreamUrl = ApiBase + '/metrics/stream'

export function getUploadUrl(path: string, name: string): string {
  return (
    ApiBase +
    '/upload?path=' +
    encodeURIComponent(path) +
    '&name=' +
    encodeURIComponent(name)
  )
}

export async function createFolder(path: string, name: string): Promise<FolderResponse> {
  const response = await fetch(
    ApiBase +
      '/folders?path=' +
      encodeURIComponent(path) +
      '&name=' +
      encodeURIComponent(name),
    { method: 'POST' }
  )
  const body = (await response.json().catch(() => null)) as
    | (FolderResponse & { error?: string })
    | null
  if (!response.ok) {
    throw new Error(body?.error || 'Request failed with status ' + response.status)
  }
  return body as FolderResponse
}
