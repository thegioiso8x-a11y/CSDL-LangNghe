import apiClient from '../axios'
import type { ApiResponse, PagedResult } from '../../types/api'
import type {
  ExportCategoryDto,
  CreateExportCategoryDto,
  UpdateExportCategoryDto,
  ExportCategoryFilter,
} from '../../types/categories'

// ExportCategories (Nhóm mặt hàng xuất khẩu)
export const getExportCategories = async (
  params: ExportCategoryFilter
): Promise<ApiResponse<PagedResult<ExportCategoryDto>>> => {
  const res = await apiClient.get<ApiResponse<PagedResult<ExportCategoryDto>>>('/export-categories', { params })
  return res.data
}

export const getExportCategoryById = async (id: number): Promise<ApiResponse<ExportCategoryDto>> => {
  const res = await apiClient.get<ApiResponse<ExportCategoryDto>>(`/export-categories/${id}`)
  return res.data
}

export const createExportCategory = async (
  dto: CreateExportCategoryDto
): Promise<ApiResponse<number>> => {
  const res = await apiClient.post<ApiResponse<number>>('/export-categories', dto)
  return res.data
}

export const updateExportCategory = async ({
  id,
  data,
}: {
  id: number
  data: UpdateExportCategoryDto
}): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.put<ApiResponse<boolean>>(`/export-categories/${id}`, data)
  return res.data
}

export const deleteExportCategory = async (id: number): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.delete<ApiResponse<boolean>>(`/export-categories/${id}`)
  return res.data
}
