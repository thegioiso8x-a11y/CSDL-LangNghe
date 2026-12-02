import apiClient from '../axios'
import type { ApiResponse, PagedResult } from '../../types/api'
import type {
  VillageTypeDto,
  CreateVillageTypeDto,
  UpdateVillageTypeDto,
  VillageTypeFilter,
} from '../../types/categories'

// VillageTypes (Loại hình làng nghề)
export const getVillageTypes = async (
  params: VillageTypeFilter
): Promise<ApiResponse<PagedResult<VillageTypeDto>>> => {
  const res = await apiClient.get<ApiResponse<PagedResult<VillageTypeDto>>>('/village-types', { params })
  return res.data
}

export const getVillageTypeById = async (id: number): Promise<ApiResponse<VillageTypeDto>> => {
  const res = await apiClient.get<ApiResponse<VillageTypeDto>>(`/village-types/${id}`)
  return res.data
}

export const createVillageType = async (dto: CreateVillageTypeDto): Promise<ApiResponse<number>> => {
  const res = await apiClient.post<ApiResponse<number>>('/village-types', dto)
  return res.data
}

export const updateVillageType = async ({
  id,
  data,
}: {
  id: number
  data: UpdateVillageTypeDto
}): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.put<ApiResponse<boolean>>(`/village-types/${id}`, data)
  return res.data
}

export const deleteVillageType = async (id: number): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.delete<ApiResponse<boolean>>(`/village-types/${id}`)
  return res.data
}
