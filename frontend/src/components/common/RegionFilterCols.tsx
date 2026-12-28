import { useEffect } from 'react'
import { Select } from 'antd'
import type { RegionTreeDto } from '../../types/categories'
import { normalizeSearchText } from '../../utils/text'

export interface DataScopeRegionLocks {
  provinceId?: number
  communeId?: number
}

/**
 * Xác định địa bàn bị khóa theo DataScope:
 *  - DataScope=1 (TW): không khóa.
 *  - DataScope=2 (Tỉnh): khóa Tỉnh = regionId của user.
 *  - DataScope=3 (Xã): khóa cả Tỉnh (suy ra từ cây địa bàn) và Xã = regionId của user.
 */
export const getDataScopeRegionLocks = (
  regions: RegionTreeDto[],
  dataScope?: number | null,
  userRegionId?: number | null
): DataScopeRegionLocks => {
  if (!userRegionId || !dataScope) return {}

  if (dataScope === 2) {
    return { provinceId: userRegionId }
  }

  if (dataScope === 3) {
    const province = regions.find(
      (item) => item.id === userRegionId || item.children.some((child) => child.id === userRegionId)
    )
    return {
      provinceId: province?.id ?? userRegionId,
      communeId: userRegionId,
    }
  }

  return {}
}

interface RegionFilterColsProps {
  regions: RegionTreeDto[]
  provinceId?: number
  communeId?: number
  onProvinceChange: (value?: number) => void
  onCommuneChange: (value?: number) => void
  dataScope?: number | null
  userRegionId?: number | null
  disabled?: boolean
  loading?: boolean
}

export default function RegionFilterCols({
  regions,
  provinceId,
  communeId,
  onProvinceChange,
  onCommuneChange,
  dataScope,
  userRegionId,
  disabled,
  loading,
}: RegionFilterColsProps) {
  const locks = getDataScopeRegionLocks(regions, dataScope, userRegionId)
  const isProvinceLocked = locks.provinceId !== undefined
  const isCommuneLocked = locks.communeId !== undefined
  const effectiveProvinceId = locks.provinceId ?? provinceId
  const effectiveCommuneId = locks.communeId ?? communeId

  // Đồng bộ giá trị bị khóa vào state của trang cha để gửi kèm query.
  useEffect(() => {
    if (locks.provinceId !== undefined && locks.provinceId !== provinceId) {
      onProvinceChange(locks.provinceId)
    }
  }, [locks.provinceId, provinceId, onProvinceChange])

  useEffect(() => {
    if (locks.communeId !== undefined && locks.communeId !== communeId) {
      onCommuneChange(locks.communeId)
    }
  }, [locks.communeId, communeId, onCommuneChange])

  const provinceOptions = regions.map((province) => ({
    value: province.id,
    label: province.name,
  }))
  const selectedProvince = regions.find((province) => province.id === effectiveProvinceId)
  const communeOptions = (selectedProvince?.children ?? []).map((commune) => ({
    value: commune.id,
    label: commune.name,
  }))

  const filterByLabel = (input: string, option?: { label?: unknown }) =>
    normalizeSearchText(String(option?.label ?? '')).includes(normalizeSearchText(input))

  const handleProvinceChange = (value?: number) => {
    onProvinceChange(value)
    // Đổi/xóa Tỉnh -> reset Xã để tránh lệch cặp Tỉnh - Xã.
    if (!isCommuneLocked) {
      onCommuneChange(undefined)
    }
  }

  return (
    <>
      <Select
        allowClear={!isProvinceLocked}
        showSearch
        loading={loading}
        optionFilterProp="label"
        filterOption={filterByLabel}
        placeholder="Chọn tỉnh / thành phố"
        options={provinceOptions}
        value={effectiveProvinceId}
        disabled={disabled || isProvinceLocked}
        onChange={handleProvinceChange}
        style={{ width: 240 }}
      />
      <Select
        allowClear={!isCommuneLocked}
        showSearch
        loading={loading}
        optionFilterProp="label"
        filterOption={filterByLabel}
        placeholder="Chọn phường / xã / đặc khu"
        options={communeOptions}
        value={effectiveCommuneId}
        disabled={disabled || !effectiveProvinceId || isCommuneLocked}
        onChange={(value?: number) => onCommuneChange(value)}
        style={{ width: 240 }}
      />
    </>
  )
}
