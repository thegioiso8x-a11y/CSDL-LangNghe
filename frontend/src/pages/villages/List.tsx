import React, { useState } from 'react'
import {
  Card,
  Input,
  Button,
  Space,
  Tag,
  Select,
  Typography,
  Modal,
  Descriptions,
  Spin,
  Popconfirm,
  Badge,
  Row,
  Col,
  Statistic,
  Dropdown,
  Tooltip,
  message,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import type { MenuProps } from 'antd'
import {
  PlusOutlined,
  EditOutlined,
  DeleteOutlined,
  EyeOutlined,
  CheckCircleOutlined,
  StopOutlined,
  BankOutlined,
  ClockCircleOutlined,
  SafetyCertificateOutlined,
  DownloadOutlined,
  UploadOutlined,
} from '@ant-design/icons'
import { useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { DataTable } from '../../components/common/DataTable'
import { DeleteConfirm } from '../../components/common/DeleteConfirm'
import { PermissionGate } from '../../components/common/PermissionGate'
import { useList, useDelete, useUpdate } from '../../hooks/useCRUD'
import { getApiErrorMessage } from '../../hooks/useApiError'
import {
  getVillages,
  deleteVillage,
  publishVillage,
  getVillageById,
  getVillageStats,
  exportVillagesSummaryProvince,
  exportVillagesDetailed,
  exportVillagesSummaryTraditional,
} from '../../api/villages'
import { getRegionTree } from '../../api/categories/regions'
import { getVillageTypes } from '../../api/categories/villageTypes'
import { getIndustryGroups } from '../../api/categories/industryGroups'
import { VillageImport } from './Import'
import type {
  VillageListDto,
  VillageFilterDto,
  VillageDetailDto,
} from '../../types/entities'
import { formatDate } from '../../utils/format'

const { Title } = Typography

export const VillageList: React.FC = () => {
  const navigate = useNavigate()

  const [filter, setFilter] = useState<VillageFilterDto>({
    page: 1,
    pageSize: 10,
    keyword: undefined,
    provinceId: undefined,
    communeId: undefined,
    villageTypeId: undefined,
    industryGroupId: undefined,
    isPublished: undefined,
  })

  // State cho Modal xem chi tiết
  const [detailId, setDetailId] = useState<number | null>(null)

  // State cho Modal Import Excel
  const [importOpen, setImportOpen] = useState(false)

  // 1. Dữ liệu danh sách làng nghề
  const { data, isLoading } = useList('villages', getVillages, filter)

  // 1b. Thống kê tổng quan cho các thẻ KPI (thay đổi linh hoạt theo bộ lọc hiện tại)
  const { data: statsData } = useQuery({
    queryKey: ['village-stats', filter],
    queryFn: () => getVillageStats(filter),
  })
  const stats = statsData?.data

  // 2. Dữ liệu danh mục để filter
  const { data: treeData } = useQuery({
    queryKey: ['regions', 'tree'],
    queryFn: getRegionTree,
  })

  const { data: villageTypesData } = useQuery({
    queryKey: ['village-types', { pageSize: 100, isActive: true }],
    queryFn: () => getVillageTypes({ pageSize: 100, isActive: true }),
  })

  const { data: industryGroupsData } = useQuery({
    queryKey: ['industry-groups', { pageSize: 100, isActive: true }],
    queryFn: () => getIndustryGroups({ pageSize: 100, isActive: true }),
  })

  // 3. Chi tiết làng nghề khi bấm Xem
  const { data: detailData, isLoading: isLoadingDetail } = useQuery({
    queryKey: ['villages', detailId],
    queryFn: () => getVillageById(detailId!),
    enabled: Boolean(detailId),
  })

  // 4. Mutations
  const deleteMutation = useDelete(deleteVillage, 'villages')
  const publishMutation = useUpdate(publishVillage, 'villages', {
    successMessage: 'Cập nhật trạng thái công bố thành công!',
  })

  const handleSearch = (value: string) => {
    setFilter((prev) => ({
      ...prev,
      page: 1,
      keyword: value.trim() || undefined,
    }))
  }

  const handleProvinceChange = (provinceId: number | undefined) => {
    setFilter((prev) => ({
      ...prev,
      page: 1,
      provinceId,
      communeId: undefined, // Reset xã khi đổi tỉnh
    }))
  }

  const handleCommuneChange = (communeId: number | undefined) => {
    setFilter((prev) => ({
      ...prev,
      page: 1,
      communeId,
    }))
  }

  // Kích hoạt tải file Blob về máy (giống logic nút Export ở trang Dashboard).
  const triggerDownload = (blob: Blob, fileName: string) => {
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = fileName
    document.body.appendChild(link)
    link.click()
    link.remove()
    URL.revokeObjectURL(url)
  }

  // Xuất báo cáo Excel theo bộ lọc hiện tại của trang.
  const handleExport = async (
    exporter: (params: VillageFilterDto) => Promise<{ blob: Blob; fileName: string | null }>,
    defaultName: string
  ) => {
    try {
      const result = await exporter(filter)
      triggerDownload(result.blob, result.fileName ?? defaultName)
      message.success('Đã tải báo cáo')
    } catch (exportError: unknown) {
      message.error(getApiErrorMessage(exportError))
    }
  }

  const exportMenuItems: MenuProps['items'] = [
    {
      key: 'summary-province',
      label: 'Báo cáo tổng hợp 34 Tỉnh',
      onClick: () =>
        void handleExport(exportVillagesSummaryProvince, 'bao-cao-tong-hop-tinh.xlsx'),
    },
    {
      key: 'detailed',
      label: 'Báo cáo chi tiết Làng nghề',
      onClick: () => void handleExport(exportVillagesDetailed, 'bao-cao-chi-tiet-lang-nghe.xlsx'),
    },
    {
      key: 'summary-traditional',
      label: 'Báo cáo tổng hợp Nghề TT',
      onClick: () =>
        void handleExport(
          exportVillagesSummaryTraditional,
          'bao-cao-tong-hop-nghe-truyen-thong.xlsx'
        ),
    },
  ]

  // Danh sách Tỉnh & Xã cho bộ lọc
  const provinceList = treeData?.data ?? []
  const selectedProvince = provinceList.find((p) => p.id === filter.provinceId)
  const communeList = selectedProvince?.children ?? []

  const columns: ColumnsType<VillageListDto> = [
    {
      title: 'Mã LN',
      dataIndex: 'villageCode',
      key: 'villageCode',
      width: 95,
      align: 'center',
      ellipsis: true,
      render: (code: string) => <Tag color="blue">{code}</Tag>,
    },
    {
      title: 'Mã định danh',
      dataIndex: 'identifierCode',
      key: 'identifierCode',
      width: 135,
      align: 'center',
      ellipsis: true,
      render: (code: string | null) => (code ? <Tag color="geekblue">{code}</Tag> : '-'),
    },
    {
      title: 'Tên làng nghề',
      dataIndex: 'name',
      key: 'name',
      minWidth: 260,
      render: (name: string, record) => (
        <Tooltip title={name}>
          <a
            onClick={() => setDetailId(record.id)}
            style={{
              fontWeight: 500,
              display: '-webkit-box',
              WebkitLineClamp: 2,
              WebkitBoxOrient: 'vertical',
              overflow: 'hidden',
              wordBreak: 'break-word',
            }}
          >
            {name}
          </a>
        </Tooltip>
      ),
    },
    {
      title: 'Tỉnh / TP',
      dataIndex: 'provinceName',
      key: 'provinceName',
      width: 120,
      ellipsis: true,
      render: (val: string | null) => val || '-',
    },
    {
      title: 'Xã / Phường',
      dataIndex: 'communeName',
      key: 'communeName',
      width: 135,
      ellipsis: true,
      render: (val: string | null) => val || '-',
    },
    {
      title: 'Loại hình',
      dataIndex: 'villageTypeName',
      key: 'villageTypeName',
      width: 150,
      ellipsis: true,
      render: (val: string | null) =>
        val ? <Tag color="cyan">{val}</Tag> : '-',
    },
    {
      title: 'Phân loại',
      dataIndex: 'classificationName',
      key: 'classificationName',
      width: 95,
      align: 'center',
      ellipsis: true,
      render: (val: string | null) =>
        val ? <Tag color="purple">{val}</Tag> : '-',
    },
    {
      title: 'Trạng thái',
      key: 'status',
      width: 125,
      align: 'center',
      render: (_, record) => (
        <Space direction="vertical" size="small">
          {record.status === 1 ? (
            <Badge status="success" text="Hoạt động" />
          ) : record.status === 2 ? (
            <Badge status="error" text="Tạm ngừng" />
          ) : (
            <Badge status="default" text="Bản nháp" />
          )}
          {record.isPublished ? (
            <Tag color="green">Đã công bố</Tag>
          ) : (
            <Tag color="orange">Chưa công bố</Tag>
          )}
        </Space>
      ),
    },
    {
      title: 'Thao tác',
      key: 'action',
      width: 115,
      align: 'center',
      fixed: 'right',
      render: (_, record) => (
        <Space size="small">
          <Button
            type="text"
            icon={<EyeOutlined />}
            onClick={() => setDetailId(record.id)}
            title="Xem chi tiết"
          />

          <PermissionGate permission="VILLAGE.UPDATE">
            <Button
              type="text"
              icon={<EditOutlined />}
              onClick={() => navigate(`/villages/${record.id}/edit`)}
              title="Chỉnh sửa"
            />
          </PermissionGate>

          <PermissionGate permission="VILLAGE.PUBLISH">
            <Popconfirm
              title={
                record.isPublished
                  ? 'Hủy công bố làng nghề này?'
                  : 'Công bố công khai làng nghề này?'
              }
              onConfirm={() =>
                publishMutation.mutate({
                  id: record.id,
                  publish: !record.isPublished,
                })
              }
              okText="Đồng ý"
              cancelText="Hủy"
            >
              <Button
                type="text"
                icon={
                  record.isPublished ? (
                    <StopOutlined style={{ color: '#faad14' }} />
                  ) : (
                    <CheckCircleOutlined style={{ color: '#52c41a' }} />
                  )
                }
                title={record.isPublished ? 'Hủy công bố' : 'Công bố'}
              />
            </Popconfirm>
          </PermissionGate>

          <PermissionGate permission="VILLAGE.DELETE">
            <DeleteConfirm
              title={`Bạn có chắc muốn xóa vĩnh viễn làng nghề "${record.name}"?`}
              onConfirm={() => deleteMutation.mutate(record.id)}
            >
              <Button
                type="text"
                danger
                icon={<DeleteOutlined />}
                title="Xóa làng nghề"
              />
            </DeleteConfirm>
          </PermissionGate>
        </Space>
      ),
    },
  ]

  const detail: VillageDetailDto | null = detailData?.data ?? null

  return (
    <div>
      <Card style={{ marginBottom: 16 }}>
        <div
          style={{
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
            flexWrap: 'wrap',
            gap: 12,
          }}
        >
          <div>
            <Title level={4} style={{ margin: 0 }}>
              Quản lý Làng nghề
            </Title>
          </div>
          <Space wrap>
            <PermissionGate permission="VILLAGE.READ">
              <Dropdown menu={{ items: exportMenuItems }} trigger={['click']}>
                <Button icon={<DownloadOutlined />}>Xuất báo cáo</Button>
              </Dropdown>
            </PermissionGate>
            <PermissionGate permission="VILLAGE.CREATE">
              <Button icon={<UploadOutlined />} onClick={() => setImportOpen(true)}>
                Import Excel
              </Button>
            </PermissionGate>
            <PermissionGate permission="VILLAGE.CREATE">
              <Button
                type="primary"
                icon={<PlusOutlined />}
                onClick={() => navigate('/villages/create')}
              >
                Thêm làng nghề
              </Button>
            </PermissionGate>
          </Space>
        </div>

        {/* Bộ lọc đa tiêu chí */}
        <div style={{ marginTop: 16, display: 'flex', gap: 12, flexWrap: 'wrap' }}>
          <Input.Search
            placeholder="Tìm theo mã hoặc tên làng nghề..."
            allowClear
            onSearch={handleSearch}
            style={{ width: 260 }}
          />

          <Select
            placeholder="Lọc Tỉnh / TP"
            allowClear
            showSearch
            style={{ width: 180 }}
            value={filter.provinceId}
            onChange={handleProvinceChange}
            options={provinceList.map((p) => ({
              label: p.name,
              value: p.id,
            }))}
            filterOption={(input, option) =>
              (option?.label ?? '').toLowerCase().includes(input.toLowerCase())
            }
          />

          <Select
            placeholder="Lọc Xã / Phường"
            allowClear
            showSearch
            disabled={!filter.provinceId}
            style={{ width: 180 }}
            value={filter.communeId}
            onChange={handleCommuneChange}
            options={communeList.map((c) => ({
              label: c.name,
              value: c.id,
            }))}
            filterOption={(input, option) =>
              (option?.label ?? '').toLowerCase().includes(input.toLowerCase())
            }
          />

          <Select
            placeholder="Lọc Loại hình"
            allowClear
            style={{ width: 180 }}
            value={filter.villageTypeId}
            onChange={(val) => setFilter((prev) => ({ ...prev, page: 1, villageTypeId: val }))}
            options={(villageTypesData?.data?.items ?? []).map((vt) => ({
              label: vt.name,
              value: vt.id,
            }))}
          />

          <Select
            placeholder="Lọc Nhóm ngành"
            allowClear
            style={{ width: 180 }}
            value={filter.industryGroupId}
            onChange={(val) =>
              setFilter((prev) => ({ ...prev, page: 1, industryGroupId: val }))
            }
            options={(industryGroupsData?.data?.items ?? []).map((ig) => ({
              label: ig.name,
              value: ig.id,
            }))}
          />

          <Select
            placeholder="Lọc Công bố"
            allowClear
            style={{ width: 140 }}
            value={filter.isPublished}
            onChange={(val) => setFilter((prev) => ({ ...prev, page: 1, isPublished: val }))}
            options={[
              { label: 'Đã công bố', value: true },
              { label: 'Chưa công bố', value: false },
            ]}
          />
        </div>
      </Card>

      {/* Thẻ thống kê KPI */}
      <Row gutter={[16, 16]} style={{ marginBottom: 16 }}>
        <Col xs={24} sm={12} lg={6}>
          <Card bordered={false}>
            <Statistic
              title="Tổng số làng nghề"
              value={stats?.totalVillages ?? 0}
              prefix={<BankOutlined style={{ color: '#1677ff' }} />}
              valueStyle={{ color: '#1677ff' }}
            />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card bordered={false}>
            <Statistic
              title="Đang hoạt động"
              value={stats?.activeVillages ?? 0}
              prefix={<CheckCircleOutlined style={{ color: '#52c41a' }} />}
              valueStyle={{ color: '#52c41a' }}
            />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card bordered={false}>
            <Statistic
              title="Chờ duyệt / Nháp"
              value={stats?.pendingVillages ?? 0}
              prefix={<ClockCircleOutlined style={{ color: '#faad14' }} />}
              valueStyle={{ color: '#faad14' }}
            />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card bordered={false}>
            <Statistic
              title="Đã công bố"
              value={stats?.publishedVillages ?? 0}
              prefix={<SafetyCertificateOutlined style={{ color: '#722ed1' }} />}
              valueStyle={{ color: '#722ed1' }}
            />
          </Card>
        </Col>
      </Row>

      <Card>
        <DataTable<VillageListDto>
          columns={columns}
          dataSource={data?.data?.items ?? []}
          loading={isLoading}
          size="middle"
          scroll={{ x: 1180 }}
          pagination={{
            current: filter.page,
            pageSize: filter.pageSize,
            total: data?.data?.totalCount ?? 0,
          }}
          onChange={(pagination) => {
            setFilter((prev) => ({
              ...prev,
              page: pagination.current,
              pageSize: pagination.pageSize,
            }))
          }}
        />
      </Card>

      {/* Modal xem chi tiết */}
      <Modal
        title={`Chi tiết Làng nghề: ${detail?.name ?? ''}`}
        open={Boolean(detailId)}
        onCancel={() => setDetailId(null)}
        footer={[
          <Button key="close" onClick={() => setDetailId(null)}>
            Đóng
          </Button>,
          detail && (
            <PermissionGate key="edit" permission="VILLAGE.UPDATE">
              <Button
                type="primary"
                icon={<EditOutlined />}
                onClick={() => {
                  setDetailId(null)
                  navigate(`/villages/${detail.id}/edit`)
                }}
              >
                Chỉnh sửa
              </Button>
            </PermissionGate>
          ),
        ]}
        width={760}
      >
        {isLoadingDetail || !detail ? (
          <div style={{ textAlign: 'center', padding: 24 }}>
            <Spin tip="Đang tải chi tiết..." />
          </div>
        ) : (
          <Descriptions bordered column={2} size="small" style={{ marginTop: 12 }}>
            <Descriptions.Item label="Mã làng nghề">
              <Tag color="blue">{detail.villageCode}</Tag>
            </Descriptions.Item>
            <Descriptions.Item label="Mã định danh">
              {detail.identifierCode ? <Tag color="geekblue">{detail.identifierCode}</Tag> : '-'}
            </Descriptions.Item>
            <Descriptions.Item label="Tên làng nghề" span={2}>
              <strong>{detail.name}</strong>
            </Descriptions.Item>

            <Descriptions.Item label="Tỉnh / Thành phố">
              {detail.provinceName || '-'}
            </Descriptions.Item>
            <Descriptions.Item label="Xã / Phường">
              {detail.communeName || '-'}
            </Descriptions.Item>

            <Descriptions.Item label="Địa chỉ cụ thể" span={2}>
              {detail.address || '-'}
            </Descriptions.Item>

            <Descriptions.Item label="Quyết định công nhận">
              {detail.recognitionDecision || '-'}
            </Descriptions.Item>
            <Descriptions.Item label="Ngày công nhận">
              {formatDate(detail.recognitionDate)}
            </Descriptions.Item>

            <Descriptions.Item label="Loại hình làng nghề">
              {detail.villageTypeName ? (
                <Tag color="cyan">{detail.villageTypeName}</Tag>
              ) : (
                '-'
              )}
            </Descriptions.Item>
            <Descriptions.Item label="Nhóm ngành nghề">
              {detail.industryGroupName || '-'}
            </Descriptions.Item>

            <Descriptions.Item label="Phân loại">
              {detail.classificationName ? (
                <Tag color="purple">{detail.classificationName}</Tag>
              ) : (
                '-'
              )}
            </Descriptions.Item>
            <Descriptions.Item label="Cần bảo tồn / khôi phục">
              {detail.needRestoration ? (
                <Tag color="warning">Cần bảo tồn</Tag>
              ) : (
                'Không'
              )}
            </Descriptions.Item>

            <Descriptions.Item label="Trạng thái">
              {detail.status === 1 ? (
                <Badge status="success" text="Hoạt động" />
              ) : detail.status === 2 ? (
                <Badge status="error" text="Tạm ngừng" />
              ) : (
                <Badge status="default" text="Bản nháp" />
              )}
            </Descriptions.Item>
            <Descriptions.Item label="Công bố">
              {detail.isPublished ? (
                <Tag color="green">Đã công bố ({formatDate(detail.publishedAt)})</Tag>
              ) : (
                <Tag color="orange">Chưa công bố</Tag>
              )}
            </Descriptions.Item>

            <Descriptions.Item label="Ngày tạo">
              {formatDate(detail.createdAt)}
            </Descriptions.Item>
            <Descriptions.Item label="Cập nhật lần cuối">
              {formatDate(detail.updatedAt)}
            </Descriptions.Item>
          </Descriptions>
        )}
      </Modal>

      {/* Modal Import Excel danh sách làng nghề */}
      <VillageImport open={importOpen} onClose={() => setImportOpen(false)} />
    </div>
  )
}

export default VillageList
