import { useEffect, useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { SearchOutlined } from '@ant-design/icons'
import { Button, Card, Empty, Input, Select, Space, Typography } from 'antd'
import { getRegionTree } from '../../api/categories/regions'
import { getVillageTypes } from '../../api/categories/villageTypes'
import { getVillagesGeo } from '../../api/villages'
import PageLoading from '../../components/common/PageLoading'
import type { VillageGeoDto } from '../../types/entities'

const { Title, Text } = Typography
const MAP_STYLE = 'https://tiles.openfreemap.org/styles/liberty'
const maplibregl = (window as any).maplibregl

// Dữ liệu GeoJSON Quần đảo và Vùng biển Hoàng Sa, Trường Sa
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
    {
      type: 'Feature',
      properties: {
        name: 'Vùng biển Hoàng Sa',
        type: 'area',
      },
      geometry: {
        type: 'Polygon',
        coordinates: [
          [
            [111.0, 15.75],
            [113.0, 15.75],
            [113.0, 17.25],
            [111.0, 17.25],
            [111.0, 15.75],
          ],
        ],
      },
    },
    {
      type: 'Feature',
      properties: {
        name: 'Vùng biển Trường Sa',
        type: 'area',
      },
      geometry: {
        type: 'Polygon',
        coordinates: [
          [
            [111.5, 6.5],
            [117.33, 6.5],
            [117.33, 12.0],
            [111.5, 12.0],
            [111.5, 6.5],
          ],
        ],
      },
    },
  ],
}

interface GeoFilters {
  provinceId?: number
  villageTypeId?: number
  keyword?: string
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

/**
 * Hiển thị các làng nghề đã có tọa độ trên bản đồ số Việt Nam.
 */
export default function MapPage() {
  const [formFilters, setFormFilters] = useState<GeoFilters>({})
  const [filters, setFilters] = useState<GeoFilters>({})
  const mapContainer = useRef<HTMLDivElement>(null)
  const map = useRef<any>(null)
  const markers = useRef<any[]>([])
  const popup = useRef<any>(null)

  const { data: geoData, isLoading: isLoadingVillages } = useQuery({
    queryKey: ['villages', 'geo', filters],
    queryFn: () => getVillagesGeo(filters),
  })

  const { data: regionsData, isLoading: isLoadingRegions } = useQuery({
    queryKey: ['regions', 'tree'],
    queryFn: getRegionTree,
  })

  const { data: villageTypesData, isLoading: isLoadingVillageTypes } = useQuery({
    queryKey: ['village-types', { pageSize: 100, isActive: true }],
    queryFn: () => getVillageTypes({ pageSize: 100, isActive: true }),
  })

  const villages = geoData?.data ?? []
  const provinceOptions = (regionsData?.data ?? []).map((province) => ({
    value: province.id,
    label: province.name,
  }))
  const villageTypeOptions = (villageTypesData?.data?.items ?? []).map((villageType) => ({
    value: villageType.id,
    label: villageType.name,
  }))
  const isLoading = isLoadingVillages || isLoadingRegions || isLoadingVillageTypes

  const handleSearch = () => {
    popup.current?.remove()
    setFilters({
      provinceId: formFilters.provinceId,
      villageTypeId: formFilters.villageTypeId,
      keyword: formFilters.keyword?.trim() || undefined,
    })
  }

  const updateFilter = <Key extends keyof GeoFilters>(key: Key, value: GeoFilters[Key]) => {
    setFormFilters((current) => ({ ...current, [key]: value }))
  }

  useEffect(() => {
    if (!mapContainer.current || !maplibregl || map.current) return

    const mapInstance = new maplibregl.Map({
      container: mapContainer.current,
      style: MAP_STYLE,
      center: [108.5, 14.5], // Dịch tâm nhẹ về phía Đông để bao quát cả đất liền và biển đảo
      zoom: 4.5,
    })
    map.current = mapInstance
    mapInstance.addControl(new maplibregl.NavigationControl(), 'top-right')

    mapInstance.on('load', () => {
      // 1. Ưu tiên hiển thị tên tiếng Việt trên các lớp nhãn của bản đồ nền
      const style = mapInstance.getStyle()
      style?.layers?.forEach((layer: any) => {
        if (layer.type === 'symbol' && layer.layout?.['text-field']) {
          mapInstance.setLayoutProperty(layer.id, 'text-field', [
            'coalesce',
            ['get', 'name:vi'],
            ['get', 'name'],
          ])
        }
      })

      // 2. Thêm nguồn dữ liệu GeoJSON cho Hoàng Sa và Trường Sa
      if (!mapInstance.getSource('vietnam-archipelagos')) {
        mapInstance.addSource('vietnam-archipelagos', {
          type: 'geojson',
          data: VIETNAM_ARCHIPELAGOS_GEOJSON,
        })

        // Lớp nền vùng biển (Polygon)
        mapInstance.addLayer({
          id: 'archipelagos-area-fill',
          type: 'fill',
          source: 'vietnam-archipelagos',
          filter: ['==', ['get', 'type'], 'area'],
          paint: {
            'fill-color': '#1677ff',
            'fill-opacity': 0.06,
          },
        })

        // Lớp đường viền nét đứt vùng biển (Polygon)
        mapInstance.addLayer({
          id: 'archipelagos-area-outline',
          type: 'line',
          source: 'vietnam-archipelagos',
          filter: ['==', ['get', 'type'], 'area'],
          paint: {
            'line-color': '#cf1322',
            'line-width': 1.5,
            'line-dasharray': [4, 3],
            'line-opacity': 0.7,
          },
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
  }, [isLoading])

  useEffect(() => {
    if (!map.current || !maplibregl) return

    markers.current.forEach((marker) => marker.remove())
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

  if (isLoading) {
    return <PageLoading />
  }

  return (
    <div>
      <Card style={{ marginBottom: 16 }}>
        <Space direction="vertical" size="middle" style={{ width: '100%' }}>
          <Title level={4} style={{ margin: 0 }}>
            Bản đồ số làng nghề
          </Title>
          <Space wrap>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn tỉnh / thành phố"
              options={provinceOptions}
              value={formFilters.provinceId}
              onChange={(value: number | undefined) => updateFilter('provinceId', value)}
              style={{ width: 240 }}
            />
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn loại hình làng nghề"
              options={villageTypeOptions}
              value={formFilters.villageTypeId}
              onChange={(value: number | undefined) => updateFilter('villageTypeId', value)}
              style={{ width: 240 }}
            />
            <Input
              allowClear
              prefix={<SearchOutlined />}
              placeholder="Tìm theo tên hoặc mã làng nghề"
              value={formFilters.keyword}
              onChange={(event) => updateFilter('keyword', event.target.value)}
              onPressEnter={handleSearch}
              style={{ width: 280 }}
            />
            <Button type="primary" icon={<SearchOutlined />} onClick={handleSearch}>
              Tìm kiếm
            </Button>
            <Text type="secondary">Tìm thấy {villages.length} làng nghề</Text>
          </Space>
        </Space>
      </Card>

      {villages.length === 0 && (
        <Card style={{ marginBottom: 16 }}>
          <Empty description="Không tìm thấy làng nghề đã có tọa độ phù hợp." />
        </Card>
      )}

      <div
        ref={mapContainer}
        style={{
          display: villages.length === 0 ? 'none' : 'block',
          height: 'calc(100vh - 230px)',
          minHeight: 480,
          width: '100%',
        }}
      />
    </div>
  )
}