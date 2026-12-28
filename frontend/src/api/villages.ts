import apiClient from './axios'
import type { ApiResponse, PagedResult } from '../types/api'
import type {
  VillageListDto,
  VillageDetailDto,
  CreateVillageDto,
  UpdateVillageDto,
  VillageFilterDto,
  VillageGeoListDto,
  VillageStatsDto,
  VillageImportPreviewDto,
  VillageImportResultDto,
} from '../types/entities'

export const getVillages = async (
  params: VillageFilterDto
): Promise<ApiResponse<PagedResult<VillageListDto>>> => {
  const res = await apiClient.get<ApiResponse<PagedResult<VillageListDto>>>('/villages', { params })
  return res.data
}

export const getVillageStats = async (
  params?: VillageFilterDto
): Promise<ApiResponse<VillageStatsDto>> => {
  const res = await apiClient.get<ApiResponse<VillageStatsDto>>('/villages/stats', { params })
  return res.data
}

export const getVillageById = async (id: number): Promise<ApiResponse<VillageDetailDto>> => {
  const res = await apiClient.get<ApiResponse<VillageDetailDto>>(`/villages/${id}`)
  return res.data
}

export const getVillageByCode = async (code: string): Promise<ApiResponse<VillageDetailDto>> => {
  const res = await apiClient.get<ApiResponse<VillageDetailDto>>(`/villages/by-code/${code}`)
  return res.data
}

export const geocodeAddress = async (
  address: string
): Promise<ApiResponse<{ latitude: number; longitude: number }>> => {
  const res = await apiClient.post<ApiResponse<{ latitude: number; longitude: number }>>(
    '/villages/geocode-address',
    { address }
  )
  return res.data
}

export interface VillageGeoFilter {
  provinceId?: number
  communeId?: number
  villageTypeId?: number
  industryGroupId?: number
  classificationId?: number
  status?: number
  isPublished?: boolean
  keyword?: string
}

export const getVillagesGeo = async (
  params?: VillageGeoFilter
): Promise<ApiResponse<VillageGeoListDto>> => {
  const queryParams: Record<string, string | number | boolean> = {}
  if (params) {
    Object.entries(params).forEach(([key, value]) => {
      if (value === undefined || value === null) return
      if (typeof value === 'string') {
        const trimmed = value.trim()
        if (trimmed) queryParams[key] = trimmed
        return
      }
      queryParams[key] = value
    })
  }
  const res = await apiClient.get<ApiResponse<VillageGeoListDto>>('/villages/geo', {
    params: queryParams,
  })
  return res.data
}

export const createVillage = async (dto: CreateVillageDto): Promise<ApiResponse<number>> => {
  const res = await apiClient.post<ApiResponse<number>>('/villages', dto)
  return res.data
}

export const updateVillage = async ({
  id,
  data,
}: {
  id: number
  data: UpdateVillageDto
}): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.put<ApiResponse<boolean>>(`/villages/${id}`, data)
  return res.data
}

export const deleteVillage = async (id: number): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.delete<ApiResponse<boolean>>(`/villages/${id}`)
  return res.data
}

export const publishVillage = async ({
  id,
  publish,
}: {
  id: number
  publish: boolean
}): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.post<ApiResponse<boolean>>(`/villages/${id}/publish`, null, {
    params: { publish },
  })
  return res.data
}

/**
 * Tải file Excel báo cáo làng nghề (dạng Blob) kèm tên file từ header Content-Disposition.
 */
const exportVillageReport = async (
  endpoint: string,
  params: VillageFilterDto
): Promise<{ blob: Blob; fileName: string | null }> => {
  const response = await apiClient.get<Blob>(endpoint, {
    params,
    responseType: 'blob',
  })
  const disposition = String(response.headers['content-disposition'] ?? '')
  const encodedFileName = disposition.match(/filename\*=(?:UTF-8'')?([^;]+)/i)?.[1]
  const plainFileName = disposition.match(/filename="?([^";]+)"?/i)?.[1]
  const fileName = encodedFileName
    ? decodeURIComponent(encodedFileName.replace(/"/g, ''))
    : plainFileName ?? null
  return { blob: response.data, fileName }
}

/** Báo cáo tổng hợp 34 Tỉnh/Thành phố (Sheet 1). */
export const exportVillagesSummaryProvince = (params: VillageFilterDto) =>
  exportVillageReport('/villages/export/summary-province', params)

/** Báo cáo chi tiết danh sách làng nghề (Sheet 2). */
export const exportVillagesDetailed = (params: VillageFilterDto) =>
  exportVillageReport('/villages/export/detailed', params)

/** Báo cáo tổng hợp nghề truyền thống (Sheet 3). */
export const exportVillagesSummaryTraditional = (params: VillageFilterDto) =>
  exportVillageReport('/villages/export/summary-traditional', params)

/** Xem trước file import làng nghề (dslangnghe.xlsx), không ghi DB. */
export const previewVillageImport = async (
  file: File,
  importMode: string
): Promise<ApiResponse<VillageImportPreviewDto>> => {
  const formData = new FormData()
  formData.append('file', file)
  formData.append('importMode', importMode)
  const res = await apiClient.post<ApiResponse<VillageImportPreviewDto>>(
    '/villages/import/preview',
    formData,
    { headers: { 'Content-Type': 'multipart/form-data' } }
  )
  return res.data
}

/** Import chính thức danh sách làng nghề từ file Excel. */
export const importVillages = async (
  file: File,
  importMode: string
): Promise<ApiResponse<VillageImportResultDto>> => {
  const formData = new FormData()
  formData.append('file', file)
  formData.append('importMode', importMode)
  const res = await apiClient.post<ApiResponse<VillageImportResultDto>>('/villages/import', formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return res.data
}

/** Tải file Excel mẫu import làng nghề (dslangnghe-template.xlsx). */
export const downloadVillageImportTemplate = async (): Promise<Blob> => {
  const res = await apiClient.get<Blob>('/villages/import/template', { responseType: 'blob' })
  return res.data
}

