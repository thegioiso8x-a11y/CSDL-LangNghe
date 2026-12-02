import apiClient from '../axios'
import type { ApiResponse, PagedResult } from '../../types/api'
import type {
  RegionDto,
  RegionTreeDto,
  CreateRegionDto,
  UpdateRegionDto,
  RegionFilter,
} from '../../types/categories'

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
