import apiClient from '../axios'
import type { ApiResponse, PagedResult } from '../../types/api'
import type {
  ClassificationDto,
  CreateClassificationDto,
  UpdateClassificationDto,
  ClassificationFilter,
} from '../../types/categories'

// Classifications (Phân loại làng nghề)
export const getClassifications = async (
  params: ClassificationFilter
): Promise<ApiResponse<PagedResult<ClassificationDto>>> => {
  const res = await apiClient.get<ApiResponse<PagedResult<ClassificationDto>>>('/classifications', { params })
  return res.data
}

export const getClassificationById = async (id: number): Promise<ApiResponse<ClassificationDto>> => {
  const res = await apiClient.get<ApiResponse<ClassificationDto>>(`/classifications/${id}`)
  return res.data
}

export const createClassification = async (
  dto: CreateClassificationDto
): Promise<ApiResponse<number>> => {
  const res = await apiClient.post<ApiResponse<number>>('/classifications', dto)
  return res.data
}

export const updateClassification = async ({
  id,
  data,
}: {
  id: number
  data: UpdateClassificationDto
}): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.put<ApiResponse<boolean>>(`/classifications/${id}`, data)
  return res.data
}

export const deleteClassification = async (id: number): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.delete<ApiResponse<boolean>>(`/classifications/${id}`)
  return res.data
}
