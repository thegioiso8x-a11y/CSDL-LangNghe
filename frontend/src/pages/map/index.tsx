import { useEffect, useMemo, useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ReloadOutlined, SearchOutlined } from '@ant-design/icons'
import { Button, Card, Empty, Input, Select, Space, Typography } from 'antd'
import { getRegionTree } from '../../api/categories/regions'
import { getVillageTypes } from '../../api/categories/villageTypes'
import { getVillagesGeo, type VillageGeoFilter } from '../../api/villages'
import RegionFilterCols, { getDataScopeRegionLocks } from '../../components/common/RegionFilterCols'
import { useAuth } from '../../contexts/AuthContext'
import type { VillageGeoDto } from '../../types/entities'
import { normalizeSearchText } from '../../utils/text'

const { Title, Text } = Typography
const MAP_STYLE = 'https://tiles.openfreemap.org/styles/liberty'

// Mặc định mở bản đồ tại Hà Nội.
const DEFAULT_CENTER: [number, number] = [105.8342, 21.0278]
const DEFAULT_ZOOM = 10
// Khung nhìn bao quát đất liền + vùng biển Hoàng Sa, Trường Sa.
const VIETNAM_OVERVIEW_BOUNDS: [[number, number], [number, number]] = [
  [102.0, 6.2],
  [117.6, 23.6],
]

// Dữ liệu GeoJSON tọa độ tâm Quần đảo Hoàng Sa và Quần đảo Trường Sa
const VIETNAM_ARCHIPELAGOS_GEOJSON = {
  type: 'FeatureCollection',
  features: [
    {
      type: 'Feature',
      properties: {
        name: 'Quần đảo Hoàng Sa',
        type: 'archipelago',
      },
      geometry: {
        type: 'Point',
        coordinates: [112.0, 16.5],
      },
    },
    {
      type: 'Feature',
      properties: {
        name: 'Quần đảo Trường Sa',
        type: 'archipelago',
      },
      geometry: {
        type: 'Point',
        coordinates: [114.0, 9.0],
      },
    },
  ],
}

const createPopupContent = (village: VillageGeoDto) => {
  const content = document.createElement('div')
  content.style.minWidth = '240px'

  if (village.imageUrl) {
    const image = document.createElement('img')
    image.alt = village.name
    image.src = village.imageUrl
    image.style.cssText = 'height: 140px; margin-bottom: 8px; object-fit: cover; width: 100%;'
    content.appendChild(image)
  }

  const name = document.createElement('div')
  name.textContent = village.name
  name.style.cssText = 'font-size: 16px; font-weight: 600; margin-bottom: 6px;'
  content.appendChild(name)

  const details = [
    `Mã làng: ${village.villageCode}`,
    `Mã định danh: ${village.identifierCode ?? '-'}`,
    `Loại hình: ${village.villageTypeName ?? '-'}`,
    `Địa chỉ: ${[village.communeName, village.provinceName]
      .filter((location): location is string => Boolean(location))
      .join(', ') || '-'}`,
  ]

  details.forEach((detail) => {
    const row = document.createElement('div')
    row.textContent = detail
    content.appendChild(row)
  })

  return content
}

const getVillagesBounds = (
  items: VillageGeoDto[]
): [[number, number], [number, number]] | null => {
  if (items.length === 0) return null

  let minLng = items[0].longitude
  let maxLng = items[0].longitude
  let minLat = items[0].latitude
  let maxLat = items[0].latitude

  for (const item of items) {
    minLng = Math.min(minLng, item.longitude)
    maxLng = Math.max(maxLng, item.longitude)
    minLat = Math.min(minLat, item.latitude)
    maxLat = Math.max(maxLat, item.latitude)
  }

  return [
    [minLng, minLat],
    [maxLng, maxLat],
  ]
}

const buildGeoParams = (filters: VillageGeoFilter): VillageGeoFilter => {
  const params: VillageGeoFilter = {}
  if (filters.provinceId !== undefined) params.provinceId = filters.provinceId
  if (filters.communeId !== undefined) params.communeId = filters.communeId
  if (filters.villageTypeId !== undefined) params.villageTypeId = filters.villageTypeId
  if (filters.industryGroupId !== undefined) params.industryGroupId = filters.industryGroupId
  if (filters.classificationId !== undefined) params.classificationId = filters.classificationId
  if (filters.status !== undefined) params.status = filters.status
  if (filters.isPublished !== undefined) params.isPublished = filters.isPublished
  const keyword = filters.keyword?.trim()
  if (keyword) params.keyword = keyword
  return params
}

/**
 * Hiển thị các làng nghề đã có tọa độ trên bản đồ số Việt Nam.
 */
export default function MapPage() {
  const { user } = useAuth()
  const [draftFilters, setDraftFilters] = useState<VillageGeoFilter>({})
  const [appliedFilters, setAppliedFilters] = useState<VillageGeoFilter>({})
  const mapContainer = useRef<HTMLDivElement>(null)
  const map = useRef<any>(null)
  const markers = useRef<any[]>([])
  const popup = useRef<any>(null)

  const appliedParams = useMemo(() => buildGeoParams(appliedFilters), [appliedFilters])

  const { data: geoData, isLoading: isLoadingVillages, isFetching: isFetchingVillages } = useQuery({
    queryKey: ['villages', 'geo', appliedParams],
    queryFn: () => getVillagesGeo(appliedParams),
  })

  const { data: regionsData, isLoading: isLoadingRegions } = useQuery({
    queryKey: ['regions', 'tree'],
    queryFn: getRegionTree,
  })

  const { data: villageTypesData, isLoading: isLoadingVillageTypes } = useQuery({
    queryKey: ['village-types', { pageSize: 100, isActive: true }],
    queryFn: () => getVillageTypes({ pageSize: 100, isActive: true }),
  })

  const regions = useMemo(() => regionsData?.data ?? [], [regionsData])
  const villages = useMemo(() => geoData?.data?.items ?? [], [geoData])
  const totalCount = geoData?.data?.totalCount ?? 0
  const isLoading = isLoadingVillages || isLoadingRegions || isLoadingVillageTypes

  const locks = useMemo(
    () => getDataScopeRegionLocks(regions, user?.dataScope, user?.regionId),
    [regions, user?.dataScope, user?.regionId]
  )

  // Đồng bộ địa bàn bị khóa theo DataScope vào cả bộ lọc nháp và bộ lọc áp dụng.
  useEffect(() => {
    const lockedProvinceId = locks.provinceId
    const lockedCommuneId = locks.communeId
    if (lockedProvinceId === undefined && lockedCommuneId === undefined) return

    const mergeLocks = (current: VillageGeoFilter): VillageGeoFilter => {
      const provinceNeedsUpdate =
        lockedProvinceId !== undefined && current.provinceId !== lockedProvinceId
      const communeNeedsUpdate =
        lockedCommuneId !== undefined && current.communeId !== lockedCommuneId
      if (!provinceNeedsUpdate && !communeNeedsUpdate) return current

      const next: VillageGeoFilter = { ...current }
      if (provinceNeedsUpdate) {
        next.provinceId = lockedProvinceId
        if (lockedCommuneId === undefined) next.communeId = undefined
      }
      if (lockedCommuneId !== undefined) next.communeId = lockedCommuneId
      return next
    }

    setDraftFilters(mergeLocks)
    setAppliedFilters(mergeLocks)
  }, [locks.provinceId, locks.communeId])

  const villageTypeOptions = (villageTypesData?.data?.items ?? []).map((villageType) => ({
    value: villageType.id,
    label: villageType.name,
  }))

  const closePopup = () => {
    popup.current?.remove()
    popup.current = null
  }

  const handleProvinceChange = (value?: number) => {
    closePopup()
    setDraftFilters((current) => ({
      ...current,
      provinceId: value,
      communeId: locks.communeId ?? undefined,
    }))
  }

  const handleCommuneChange = (value?: number) => {
    closePopup()
    setDraftFilters((current) => ({ ...current, communeId: value }))
  }

  const updateDraftFilter = <Key extends keyof VillageGeoFilter>(
    key: Key,
    value: VillageGeoFilter[Key]
  ) => {
    setDraftFilters((current) => ({ ...current, [key]: value }))
  }

  const handleSearch = () => {
    closePopup()
    setAppliedFilters(buildGeoParams({ ...draftFilters, ...locks }))
  }

  const handleReset = () => {
    closePopup()
    const resetFilters: VillageGeoFilter = { ...locks }
    setDraftFilters(resetFilters)
    setAppliedFilters(resetFilters)
  }

  useEffect(() => {
    const maplibregl = (window as any).maplibregl
    if (!mapContainer.current || !maplibregl || map.current) return

    const mapInstance = new maplibregl.Map({
      container: mapContainer.current,
      style: MAP_STYLE,
      center: DEFAULT_CENTER,
      zoom: DEFAULT_ZOOM,
    })
    map.current = mapInstance
    mapInstance.addControl(new maplibregl.NavigationControl(), 'top-right')

    mapInstance.on('load', () => {
      // 1. Chỉ dùng nhãn tiếng Việt; thiếu name:vi thì ẩn nhãn (không fallback sang tên gốc có thể là tiếng Trung).
      // Bỏ qua và ẩn các lớp biển báo/số hiệu đường (shield) để tránh khung chữ nhật trắng rỗng.
      const style = mapInstance.getStyle()
      style?.layers?.forEach((layer: any) => {
        if (layer.type !== 'symbol' || !layer.layout?.['text-field']) return

        const layerId = String(layer.id ?? '').toLowerCase()
        const textFieldExpr = JSON.stringify(layer.layout['text-field'] ?? '')
        const isRoadShield =
          layerId.includes('shield') ||
          textFieldExpr.includes('"ref"') ||
          textFieldExpr.includes('{ref}') ||
          textFieldExpr.includes('road_network')

        if (isRoadShield) {
          mapInstance.setLayoutProperty(layer.id, 'visibility', 'none')
          return
        }

        mapInstance.setLayoutProperty(layer.id, 'text-field', [
          'coalesce',
          ['get', 'name:vi'],
          '',
        ])
      })

      // 2. Thêm nguồn dữ liệu GeoJSON cho Hoàng Sa và Trường Sa (chỉ điểm chấm và nhãn tên quần đảo)
      if (!mapInstance.getSource('vietnam-archipelagos')) {
        mapInstance.addSource('vietnam-archipelagos', {
          type: 'geojson',
          data: VIETNAM_ARCHIPELAGOS_GEOJSON,
        })

        // Lớp chấm tròn đánh dấu vị trí tâm quần đảo (Point)
        mapInstance.addLayer({
          id: 'archipelagos-point',
          type: 'circle',
          source: 'vietnam-archipelagos',
          filter: ['==', ['get', 'type'], 'archipelago'],
          paint: {
            'circle-radius': 5,
            'circle-color': '#cf1322',
            'circle-stroke-width': 2,
            'circle-stroke-color': '#ffffff',
          },
        })

        // Lớp nhãn tên "Quần đảo Hoàng Sa" và "Quần đảo Trường Sa"
        mapInstance.addLayer({
          id: 'archipelagos-label',
          type: 'symbol',
          source: 'vietnam-archipelagos',
          filter: ['==', ['get', 'type'], 'archipelago'],
          layout: {
            'text-field': ['get', 'name'],
            'text-font': ['Noto Sans Bold'],
            'text-size': 13,
            'text-offset': [0, 0.8],
            'text-anchor': 'top',
            'text-allow-overlap': true,
          },
          paint: {
            'text-color': '#cf1322',
            'text-halo-color': '#ffffff',
            'text-halo-width': 2,
          },
        })
      }
    })

    // Ép MapLibre tính lại kích thước sau khi khung trang đã render hoàn chỉnh.
    setTimeout(() => {
      mapInstance.resize()
    }, 200)

    return () => {
      popup.current?.remove()
      mapInstance.remove()
      map.current = null
      markers.current = []
      popup.current = null
    }
  }, [])

  useEffect(() => {
    const maplibregl = (window as any).maplibregl
    if (!map.current || !maplibregl) return

    markers.current.forEach((marker) => marker.remove())
    markers.current = []

    if (villages.length === 0) {
      popup.current?.remove()
      popup.current = null
      return
    }

    markers.current = villages.map((village) => {
      const marker = new maplibregl.Marker({ color: '#cf1322', anchor: 'bottom' })
        .setLngLat([village.longitude, village.latitude])
        .addTo(map.current)

      marker.getElement().setAttribute('aria-label', `Xem thông tin ${village.name}`)
      marker.getElement().style.cursor = 'pointer'
      marker.getElement().addEventListener('click', (event: MouseEvent) => {
        event.stopPropagation()
        popup.current?.remove()
        popup.current = new maplibregl.Popup({ anchor: 'bottom', closeOnClick: false, maxWidth: '320px' })
          .setLngLat([village.longitude, village.latitude])
          .setDOMContent(createPopupContent(village))
          .addTo(map.current)
      })

      return marker
    })

    return () => {
      markers.current.forEach((marker) => marker.remove())
      markers.current = []
    }
  }, [villages])

  // Tự động căn khung bản đồ theo kết quả lọc mới.
  useEffect(() => {
    const mapInstance = map.current
    if (!mapInstance || isFetchingVillages || villages.length === 0) return

    if (villages.length === 1) {
      const village = villages[0]
      mapInstance.flyTo({
        center: [village.longitude, village.latitude],
        zoom: 12,
        duration: 1200,
      })
      return
    }

    const bounds = getVillagesBounds(villages)
    if (bounds) {
      mapInstance.fitBounds(bounds, { padding: 80, maxZoom: 12, duration: 1200 })
    }
  }, [appliedParams, villages, isFetchingVillages])

  const showVietnamOverview = () => {
    map.current?.fitBounds(VIETNAM_OVERVIEW_BOUNDS, { padding: 24, duration: 1200 })
  }

  const filterByLabel = (input: string, option?: { label?: unknown }) =>
    normalizeSearchText(String(option?.label ?? '')).includes(normalizeSearchText(input))

  return (
    <div>
      <Card style={{ marginBottom: 16 }}>
        <Space direction="vertical" size="middle" style={{ width: '100%' }}>
          <Title level={4} style={{ margin: 0 }}>
            Bản đồ số làng nghề
          </Title>
          <Space wrap>
            <RegionFilterCols
              regions={regions}
              provinceId={draftFilters.provinceId}
              communeId={draftFilters.communeId}
              onProvinceChange={handleProvinceChange}
              onCommuneChange={handleCommuneChange}
              dataScope={user?.dataScope}
              userRegionId={user?.regionId}
              loading={isLoadingRegions || isLoadingVillages}
            />
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              filterOption={filterByLabel}
              placeholder="Chọn loại hình làng nghề"
              options={villageTypeOptions}
              value={draftFilters.villageTypeId}
              onChange={(value: number | undefined) => updateDraftFilter('villageTypeId', value)}
              style={{ width: 240 }}
            />
            <Input
              allowClear
              prefix={<SearchOutlined />}
              placeholder="Tìm theo tên hoặc mã làng nghề"
              value={draftFilters.keyword ?? ''}
              onChange={(event) => updateDraftFilter('keyword', event.target.value)}
              onPressEnter={handleSearch}
              style={{ width: 280 }}
            />
            <Button type="primary" icon={<SearchOutlined />} onClick={handleSearch}>
              Tìm kiếm
            </Button>
            <Button icon={<ReloadOutlined />} onClick={handleReset}>
              Đặt lại
            </Button>
            <Button onClick={showVietnamOverview}>Toàn cảnh VN</Button>
            <Text type="secondary">
              {isLoading
                ? 'Đang tải...'
                : `Tìm thấy ${totalCount} làng nghề${
                    totalCount > villages.length
                      ? ` (${villages.length} làng nghề có tọa độ trên bản đồ)`
                      : ''
                  }`}
            </Text>
          </Space>
        </Space>
      </Card>

      {!isLoading && !isFetchingVillages && villages.length === 0 && (
        <Card style={{ marginBottom: 16 }}>
          <Empty
            description={
              totalCount > 0
                ? `Tìm thấy ${totalCount} làng nghề phù hợp nhưng chưa có tọa độ để hiển thị trên bản đồ.`
                : 'Không tìm thấy làng nghề phù hợp.'
            }
          />
        </Card>
      )}

      <div
        ref={mapContainer}
        style={{
          height: 'calc(100vh - 230px)',
          minHeight: 480,
          width: '100%',
        }}
      />
    </div>
  )
}
