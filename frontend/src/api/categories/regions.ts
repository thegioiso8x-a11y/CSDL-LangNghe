import apiClient from '../axios'
import type { ApiResponse, PagedResult } from '../../types/api'
import type {
  RegionDto,
  RegionTreeDto,
  CreateRegionDto,
  UpdateRegionDto,
  RegionFilter,
} from '../../types/categories'
import type {
  RegionImportPreviewDto,
  RegionImportResultDto,
} from '../../types/entities'

// Regions (Địa bàn hành chính)
export const getRegions = async (params: RegionFilter): Promise<ApiResponse<PagedResult<RegionDto>>> => {
  const res = await apiClient.get<ApiResponse<PagedResult<RegionDto>>>('/regions', { params })
  return res.data
}

export const getRegionTree = async (): Promise<ApiResponse<RegionTreeDto[]>> => {
  const res = await apiClient.get<ApiResponse<RegionTreeDto[]>>('/regions/tree')
  return res.data
}

export const getRegionById = async (id: number): Promise<ApiResponse<RegionDto>> => {
  const res = await apiClient.get<ApiResponse<RegionDto>>(`/regions/${id}`)
  return res.data
}

export const createRegion = async (dto: CreateRegionDto): Promise<ApiResponse<number>> => {
  const res = await apiClient.post<ApiResponse<number>>('/regions', dto)
  return res.data
}

export const updateRegion = async ({
  id,
  data,
}: {
  id: number
  data: UpdateRegionDto
}): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.put<ApiResponse<boolean>>(`/regions/${id}`, data)
  return res.data
}

export const deleteRegion = async (id: number): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.delete<ApiResponse<boolean>>(`/regions/${id}`)
  return res.data
}

/** Xem trước file import địa bàn (DS Xa_2026), không ghi DB. */
export const previewRegionImport = async (
  file: File,
  importMode: string
): Promise<ApiResponse<RegionImportPreviewDto>> => {
  const formData = new FormData()
  formData.append('file', file)
  formData.append('importMode', importMode)
  const res = await apiClient.post<ApiResponse<RegionImportPreviewDto>>(
    '/regions/import/preview',
    formData,
    { headers: { 'Content-Type': 'multipart/form-data' } }
  )
  return res.data
}

/** Import chính thức danh sách địa bàn hành chính từ file Excel. */
export const importRegions = async (
  file: File,
  importMode: string
): Promise<ApiResponse<RegionImportResultDto>> => {
  const formData = new FormData()
  formData.append('file', file)
  formData.append('importMode', importMode)
  const res = await apiClient.post<ApiResponse<RegionImportResultDto>>('/regions/import', formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return res.data
}

/** Tải file Excel mẫu import địa bàn (dsxa-2026-template.xlsx). */
export const downloadRegionImportTemplate = async (): Promise<Blob> => {
  const res = await apiClient.get<Blob>('/regions/import/template', { responseType: 'blob' })
  return res.data
}
