import apiClient from '../axios'
import type { ApiResponse, PagedResult } from '../../types/api'
import type {
  IndustryGroupDto,
  CreateIndustryGroupDto,
  UpdateIndustryGroupDto,
  IndustryGroupFilter,
} from '../../types/categories'

// IndustryGroups (Nhóm ngành nghề)
export const getIndustryGroups = async (
  params: IndustryGroupFilter
): Promise<ApiResponse<PagedResult<IndustryGroupDto>>> => {
  const res = await apiClient.get<ApiResponse<PagedResult<IndustryGroupDto>>>('/industry-groups', { params })
  return res.data
}

export const getIndustryGroupById = async (id: number): Promise<ApiResponse<IndustryGroupDto>> => {
  const res = await apiClient.get<ApiResponse<IndustryGroupDto>>(`/industry-groups/${id}`)
  return res.data
}

export const createIndustryGroup = async (dto: CreateIndustryGroupDto): Promise<ApiResponse<number>> => {
  const res = await apiClient.post<ApiResponse<number>>('/industry-groups', dto)
  return res.data
}

export const updateIndustryGroup = async ({
  id,
  data,
}: {
  id: number
  data: UpdateIndustryGroupDto
}): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.put<ApiResponse<boolean>>(`/industry-groups/${id}`, data)
  return res.data
}

export const deleteIndustryGroup = async (id: number): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.delete<ApiResponse<boolean>>(`/industry-groups/${id}`)
  return res.data
}
