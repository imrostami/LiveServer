export interface FileEntryDto {
  name: string
  path: string
  isDirectory: boolean
  size: number
  mtime: number
}

export interface FileListResponse {
  path: string
  entries: FileEntryDto[]
}

export interface FileFeatures {
  download: boolean
  details: boolean
  upload: boolean
  createFolder: boolean
}

export interface ServerStatus {
  mode: string
  root: string
  port: number
  host: string
  watch: boolean
  clients: number
  cssHotReload: boolean
  features: FileFeatures
}

export interface ServerInfo {
  version: string
  runtime: string
  os: string
  uptimeSeconds: number
  port: number
  mode: string
  localUrl: string
  networkUrls: string[]
}

export interface FolderResponse {
  name: string
  path: string
}

export interface MetricsSample {
  timestamp: number
  cpuPercent: number
  memoryMb: number
  downloadBps: number
  uploadBps: number
}
