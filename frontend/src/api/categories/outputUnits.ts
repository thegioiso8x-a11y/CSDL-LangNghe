import apiClient from '../axios'
import type { ApiResponse, PagedResult } from '../../types/api'
import type {
  OutputUnitDto,
  CreateOutputUnitDto,
  UpdateOutputUnitDto,
  OutputUnitFilter,
} from '../../types/categories'

// OutputUnits (Đơn vị tính sản lượng)
export const getOutputUnits = async (
  params: OutputUnitFilter
): Promise<ApiResponse<PagedResult<OutputUnitDto>>> => {
  const res = await apiClient.get<ApiResponse<PagedResult<OutputUnitDto>>>('/output-units', { params })
  return res.data
}

export const getOutputUnitById = async (id: number): Promise<ApiResponse<OutputUnitDto>> => {
  const res = await apiClient.get<ApiResponse<OutputUnitDto>>(`/output-units/${id}`)
  return res.data
}

export const createOutputUnit = async (dto: CreateOutputUnitDto): Promise<ApiResponse<number>> => {
  const res = await apiClient.post<ApiResponse<number>>('/output-units', dto)
  return res.data
}

export const updateOutputUnit = async ({
  id,
  data,
}: {
  id: number
  data: UpdateOutputUnitDto
}): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.put<ApiResponse<boolean>>(`/output-units/${id}`, data)
  return res.data
}

export const deleteOutputUnit = async (id: number): Promise<ApiResponse<boolean>> => {
  const res = await apiClient.delete<ApiResponse<boolean>>(`/output-units/${id}`)
  return res.data
}
