import React, { useEffect, useState } from 'react'
import {
  Card,
  Form,
  Button,
  Space,
  Typography,
  Spin,
  message,
  Upload,
} from 'antd'
import { ArrowLeftOutlined, SaveOutlined, InboxOutlined, PaperClipOutlined } from '@ant-design/icons'
import { useNavigate, useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import type { CreateMetricDto, UpdateMetricDto, MetricAttachmentDto } from '../../types/entities'
import {
  getPeriodicMetricById,
  createPeriodicMetric,
  updatePeriodicMetric,
} from '../../api/periodicMetrics'
import { uploadDocument } from '../../api/uploads'
import { useApiError } from '../../hooks/useApiError'

// 7 Tabs
import { TabBasic } from './tabs/TabBasic'
import { TabProductTech } from './tabs/TabProductTech'
import { TabScale } from './tabs/TabScale'
import { TabLabor } from './tabs/TabLabor'
import { TabDigital } from './tabs/TabDigital'
import { TabEnvironment } from './tabs/TabEnvironment'
import { TabTourism } from './tabs/TabTourism'

const { Title } = Typography

// Danh sách các field theo từng tab để đếm lỗi
const TAB_FIELDS: Record<string, string[]> = {
  basic: ['craftVillageId', 'reportPeriod', 'periodType', 'dataSource'],
  product: [
    'brandProtection',
    'hasOCOP3Star',
    'productionProcess',
    'exportRate',
    'exportCategoryId',
    'importMaterialRate',
  ],
  scale: [
    'householdCount',
    'enterpriseCount',
    'productionArea',
    'activeMonths',
    'output',
    'outputUnitId',
    'revenue',
    'growthRate',
  ],
  labor: ['totalLabor', 'trainedLaborRate', 'artisanCount', 'trainingNeed', 'avgIncome'],
  digital: ['digitalLevel', 'hasWebsite', 'hasMuseum', 'hasDocArchive'],
  environment: [
    'hasWasteCollection',
    'hasWasteWaterSystem',
    'hasSolidWasteSystem',
    'hasEmissionTreatment',
    'hasDedicatedZone',
    'hasSupportPolicy',
    'supportFunding',
  ],
  tourism: ['hasTourismActivity', 'hasTourLinkage', 'annualVisitors'],
}

const DEFAULT_FORM_VALUES: Partial<CreateMetricDto> = {
  periodType: 3, // Mặc định: Năm
  brandProtection: false,
  hasOCOP3Star: false,
  exportRate: 0,
  importMaterialRate: 0,
  householdCount: 0,
  enterpriseCount: 0,
  revenue: 0,
  totalLabor: 0,
  artisanCount: 0,
  hasWebsite: false,
  hasMuseum: false,
  hasDocArchive: false,
  hasWasteCollection: false,
  hasWasteWaterSystem: false,
  hasSolidWasteSystem: false,
  hasEmissionTreatment: false,
  hasDedicatedZone: false,
  hasSupportPolicy: false,
  hasTourismActivity: false,
  hasTourLinkage: false,
}

/**
 * Form nhập liệu 47 chỉ tiêu định kỳ (chia 7 tab AntD 5)
 */
export const PeriodicMetricForm: React.FC = () => {
  const navigate = useNavigate()
  const { id } = useParams<{ id: string }>()
  const isEdit = Boolean(id)
  const metricId = id ? Number(id) : 0

  const [form] = Form.useForm()
  const [submitting, setSubmitting] = useState(false)
  const [tabErrorCounts, setTabErrorCounts] = useState<Record<string, number>>({})
  // Danh sách tài liệu đính kèm đã upload thành công
  const [attachments, setAttachments] = useState<MetricAttachmentDto[]>([])
  const [uploading, setUploading] = useState(false)
  const { getErrorMessage } = useApiError()

  // Lấy chi tiết khi ở chế độ sửa
  const { data: detailData, isLoading: loadingDetail } = useQuery({
    queryKey: ['periodic-metrics', 'detail', metricId],
    queryFn: () => getPeriodicMetricById(metricId),
    enabled: isEdit && metricId > 0,
  })

  useEffect(() => {
    if (isEdit && detailData?.data) {
      const metric = detailData.data
      form.setFieldsValue({
        craftVillageId: metric.craftVillageId,
        reportPeriod: metric.reportPeriod,
        periodType: metric.periodType,
        dataSource: metric.dataSource,
        brandProtection: metric.brandProtection,
        hasOCOP3Star: metric.hasOCOP3Star,
        productionProcess: metric.productionProcess,
        exportRate: metric.exportRate,
        exportCategoryId: metric.exportCategoryId,
        importMaterialRate: metric.importMaterialRate,
        householdCount: metric.householdCount,
        enterpriseCount: metric.enterpriseCount,
        productionArea: metric.productionArea,
        activeMonths: metric.activeMonths,
        output: metric.output,
        outputUnitId: metric.outputUnitId,
        revenue: metric.revenue,
        growthRate: metric.growthRate,
        totalLabor: metric.totalLabor,
        trainedLaborRate: metric.trainedLaborRate,
        artisanCount: metric.artisanCount,
        trainingNeed: metric.trainingNeed,
        avgIncome: metric.avgIncome,
        digitalLevel: metric.digitalLevel,
        hasWebsite: metric.hasWebsite,
        hasMuseum: metric.hasMuseum,
        hasDocArchive: metric.hasDocArchive,
        hasWasteCollection: metric.hasWasteCollection,
        hasWasteWaterSystem: metric.hasWasteWaterSystem,
        hasSolidWasteSystem: metric.hasSolidWasteSystem,
        hasEmissionTreatment: metric.hasEmissionTreatment,
        hasDedicatedZone: metric.hasDedicatedZone,
        hasSupportPolicy: metric.hasSupportPolicy,
        supportFunding: metric.supportFunding,
        hasTourismActivity: metric.hasTourismActivity,
        hasTourLinkage: metric.hasTourLinkage,
        annualVisitors: metric.annualVisitors,
      })
      setAttachments(metric.attachments ?? [])
    } else if (!isEdit) {
      form.setFieldsValue(DEFAULT_FORM_VALUES)
    }
  }, [isEdit, detailData, form])

  // Xử lý submit toàn bộ 7 tab
  const handleFinish = async (values: Record<string, unknown>) => {
    setSubmitting(true)
    setTabErrorCounts({})
    try {
      if (isEdit) {
        const updateDto: UpdateMetricDto = {
          craftVillageId: Number(values.craftVillageId),
          reportPeriod: String(values.reportPeriod),
          periodType: Number(values.periodType),
          brandProtection: Boolean(values.brandProtection),
          hasOCOP3Star: Boolean(values.hasOCOP3Star),
          productionProcess: values.productionProcess ? String(values.productionProcess) : null,
          exportRate: Number(values.exportRate || 0),
          exportCategoryId: values.exportCategoryId ? Number(values.exportCategoryId) : null,
          importMaterialRate: Number(values.importMaterialRate || 0),
          householdCount: Number(values.householdCount || 0),
          enterpriseCount: Number(values.enterpriseCount || 0),
          productionArea: values.productionArea !== undefined && values.productionArea !== null ? Number(values.productionArea) : null,
          activeMonths: values.activeMonths !== undefined && values.activeMonths !== null ? Number(values.activeMonths) : null,
          output: values.output !== undefined && values.output !== null ? Number(values.output) : null,
          outputUnitId: values.outputUnitId ? Number(values.outputUnitId) : null,
          revenue: Number(values.revenue || 0),
          growthRate: values.growthRate !== undefined && values.growthRate !== null ? Number(values.growthRate) : null,
          totalLabor: Number(values.totalLabor || 0),
          trainedLaborRate: values.trainedLaborRate !== undefined && values.trainedLaborRate !== null ? Number(values.trainedLaborRate) : null,
          artisanCount: Number(values.artisanCount || 0),
          trainingNeed: values.trainingNeed ? String(values.trainingNeed) : null,
          avgIncome: values.avgIncome !== undefined && values.avgIncome !== null ? Number(values.avgIncome) : null,
          digitalLevel: values.digitalLevel !== undefined && values.digitalLevel !== null ? Number(values.digitalLevel) : null,
          hasWebsite: Boolean(values.hasWebsite),
          hasMuseum: Boolean(values.hasMuseum),
          hasDocArchive: Boolean(values.hasDocArchive),
          hasWasteCollection: Boolean(values.hasWasteCollection),
          hasWasteWaterSystem: Boolean(values.hasWasteWaterSystem),
          hasSolidWasteSystem: Boolean(values.hasSolidWasteSystem),
          hasEmissionTreatment: Boolean(values.hasEmissionTreatment),
          hasDedicatedZone: Boolean(values.hasDedicatedZone),
          hasSupportPolicy: Boolean(values.hasSupportPolicy),
          supportFunding: values.supportFunding !== undefined && values.supportFunding !== null ? Number(values.supportFunding) : null,
          hasTourismActivity: Boolean(values.hasTourismActivity),
          hasTourLinkage: Boolean(values.hasTourLinkage),
          annualVisitors: values.annualVisitors !== undefined && values.annualVisitors !== null ? Number(values.annualVisitors) : null,
          dataSource: values.dataSource ? String(values.dataSource) : null,
          attachments: attachments.length > 0 ? attachments : null,
        }
        await updatePeriodicMetric({ id: metricId, data: updateDto })
        message.success('Cập nhật chỉ tiêu định kỳ thành công')
      } else {
        const createDto: CreateMetricDto = {
          craftVillageId: Number(values.craftVillageId),
          reportPeriod: String(values.reportPeriod),
          periodType: Number(values.periodType),
          brandProtection: Boolean(values.brandProtection),
          hasOCOP3Star: Boolean(values.hasOCOP3Star),
          productionProcess: values.productionProcess ? String(values.productionProcess) : null,
          exportRate: Number(values.exportRate || 0),
          exportCategoryId: values.exportCategoryId ? Number(values.exportCategoryId) : null,
          importMaterialRate: Number(values.importMaterialRate || 0),
          householdCount: Number(values.householdCount || 0),
          enterpriseCount: Number(values.enterpriseCount || 0),
          productionArea: values.productionArea !== undefined && values.productionArea !== null ? Number(values.productionArea) : null,
          activeMonths: values.activeMonths !== undefined && values.activeMonths !== null ? Number(values.activeMonths) : null,
          output: values.output !== undefined && values.output !== null ? Number(values.output) : null,
          outputUnitId: values.outputUnitId ? Number(values.outputUnitId) : null,
          revenue: Number(values.revenue || 0),
          growthRate: values.growthRate !== undefined && values.growthRate !== null ? Number(values.growthRate) : null,
          totalLabor: Number(values.totalLabor || 0),
          trainedLaborRate: values.trainedLaborRate !== undefined && values.trainedLaborRate !== null ? Number(values.trainedLaborRate) : null,
          artisanCount: Number(values.artisanCount || 0),
          trainingNeed: values.trainingNeed ? String(values.trainingNeed) : null,
          avgIncome: values.avgIncome !== undefined && values.avgIncome !== null ? Number(values.avgIncome) : null,
          digitalLevel: values.digitalLevel !== undefined && values.digitalLevel !== null ? Number(values.digitalLevel) : null,
          hasWebsite: Boolean(values.hasWebsite),
          hasMuseum: Boolean(values.hasMuseum),
          hasDocArchive: Boolean(values.hasDocArchive),
          hasWasteCollection: Boolean(values.hasWasteCollection),
          hasWasteWaterSystem: Boolean(values.hasWasteWaterSystem),
          hasSolidWasteSystem: Boolean(values.hasSolidWasteSystem),
          hasEmissionTreatment: Boolean(values.hasEmissionTreatment),
          hasDedicatedZone: Boolean(values.hasDedicatedZone),
          hasSupportPolicy: Boolean(values.hasSupportPolicy),
          supportFunding: values.supportFunding !== undefined && values.supportFunding !== null ? Number(values.supportFunding) : null,
          hasTourismActivity: Boolean(values.hasTourismActivity),
          hasTourLinkage: Boolean(values.hasTourLinkage),
          annualVisitors: values.annualVisitors !== undefined && values.annualVisitors !== null ? Number(values.annualVisitors) : null,
          dataSource: values.dataSource ? String(values.dataSource) : null,
          attachments: attachments.length > 0 ? attachments : null,
        }
        await createPeriodicMetric(createDto)
        message.success('Tạo mới chỉ tiêu định kỳ thành công')
      }
      navigate('/periodic-metrics')
    } catch (err) {
      message.error(getErrorMessage(err))
    } finally {
      setSubmitting(false)
    }
  }

  // Khi có lỗi validate, thống kê số lỗi theo từng nhóm (Card) và cuộn tới Card đầu tiên có lỗi
  const handleFinishFailed = (errorInfo: { errorFields: Array<{ name: (string | number)[] }> }) => {
    const errorFields = errorInfo.errorFields.map((f) => String(f.name[0]))
    const counts: Record<string, number> = {}

    Object.entries(TAB_FIELDS).forEach(([groupKey, fields]) => {
      const matchCount = errorFields.filter((ef) => fields.includes(ef)).length
      if (matchCount > 0) {
        counts[groupKey] = matchCount
      }
    })

    setTabErrorCounts(counts)
    message.error('Vui lòng kiểm tra lại các trường thông tin chưa hợp lệ!')

    // Cuộn tới Card đầu tiên có lỗi
    const firstErrorGroup = Object.keys(TAB_FIELDS).find((key) => (counts[key] || 0) > 0)
    if (firstErrorGroup) {
      const el = document.getElementById(`metric-card-${firstErrorGroup}`)
      el?.scrollIntoView({ behavior: 'smooth', block: 'start' })
    }
  }

  // Tiêu đề Card kèm badge số lỗi (nếu có)
  const cardTitle = (title: string, groupKey: string) => {
    const count = tabErrorCounts[groupKey] || 0
    return (
      <Space size={6}>
        <span>{title}</span>
        {count > 0 && <span style={{ color: '#ff4d4f', fontSize: 12 }}>({count} lỗi)</span>}
      </Space>
    )
  }

  if (isEdit && loadingDetail) {
    return (
      <Card style={{ textAlign: 'center', padding: 50 }}>
        <Spin size="large" tip="Đang tải dữ liệu chỉ tiêu định kỳ..." />
      </Card>
    )
  }

  return (
    <div>
      <Card
        style={{ marginBottom: 16 }}
        title={
          <Space>
            <Button
              icon={<ArrowLeftOutlined />}
              onClick={() => navigate('/periodic-metrics')}
            >
              Quay lại
            </Button>
            <Title level={4} style={{ margin: 0 }}>
              {isEdit ? 'Cập nhật chỉ tiêu định kỳ' : 'Thêm mới chỉ tiêu định kỳ (47 chỉ tiêu)'}
            </Title>
          </Space>
        }
        extra={
          <Button
            type="primary"
            icon={<SaveOutlined />}
            loading={submitting}
            onClick={() => form.submit()}
          >
            Lưu chỉ tiêu
          </Button>
        }
      >
        <Form
          form={form}
          layout="vertical"
          onFinish={handleFinish}
          onFinishFailed={handleFinishFailed}
          onValuesChange={() => {
            // Xóa đếm lỗi khi người dùng chỉnh sửa
            if (Object.keys(tabErrorCounts).length > 0) {
              setTabErrorCounts({})
            }
          }}
        >
          {/* Bố cục dạng trang cuộn dọc: mỗi nhóm chỉ tiêu là 1 Card */}
          <Card
            id="metric-card-basic"
            type="inner"
            title={cardTitle('1. Thông tin chung & Kỳ báo cáo', 'basic')}
            style={{ marginBottom: 16 }}
          >
            <TabBasic form={form} isEdit={isEdit} />
          </Card>

          <Card
            id="metric-card-product"
            type="inner"
            title={cardTitle('2. Sản phẩm & Công nghệ', 'product')}
            style={{ marginBottom: 16 }}
          >
            <TabProductTech form={form} />
          </Card>

          <Card
            id="metric-card-scale"
            type="inner"
            title={cardTitle('3. Quy mô & Doanh thu', 'scale')}
            style={{ marginBottom: 16 }}
          >
            <TabScale form={form} />
          </Card>

          <Card
            id="metric-card-labor"
            type="inner"
            title={cardTitle('4. Nhân lực & Nghệ nhân', 'labor')}
            style={{ marginBottom: 16 }}
          >
            <TabLabor form={form} />
          </Card>

          <Card
            id="metric-card-digital"
            type="inner"
            title={cardTitle('5. Chuyển đổi số & Di sản', 'digital')}
            style={{ marginBottom: 16 }}
          >
            <TabDigital form={form} />
          </Card>

          <Card
            id="metric-card-environment"
            type="inner"
            title={cardTitle('6. Hạ tầng & Môi trường & Chính sách', 'environment')}
            style={{ marginBottom: 16 }}
          >
            <TabEnvironment form={form} />
          </Card>

          <Card
            id="metric-card-tourism"
            type="inner"
            title={cardTitle('7. Du lịch & Trải nghiệm', 'tourism')}
            style={{ marginBottom: 16 }}
          >
            <TabTourism form={form} />
          </Card>

          {/* Tài liệu đính kèm */}
          <Card type="inner" title="8. Tài liệu đính kèm" style={{ marginBottom: 16 }}>
            <Upload.Dragger
              multiple
              accept=".pdf,.doc,.docx,.xls,.xlsx"
              fileList={[]}
              showUploadList={false}
              disabled={uploading}
              customRequest={async ({ file, onSuccess, onError }) => {
                setUploading(true)
                try {
                  const res = await uploadDocument(file as File)
                  if (res.success && res.data) {
                    setAttachments((prev) => [
                      ...prev,
                      {
                        fileName: (file as File).name,
                        fileUrl: res.data as string,
                        fileSize: (file as File).size,
                      },
                    ])
                    message.success(`Đã tải lên: ${(file as File).name}`)
                    onSuccess?.(res.data)
                  } else {
                    message.error(res.message || 'Upload thất bại')
                    onError?.(new Error(res.message || 'Upload thất bại'))
                  }
                } catch (err) {
                  message.error(getErrorMessage(err))
                  onError?.(err as Error)
                } finally {
                  setUploading(false)
                }
              }}
            >
              <p className="ant-upload-drag-icon">
                <InboxOutlined />
              </p>
              <p className="ant-upload-text">Nhấn hoặc kéo thả tài liệu vào đây để tải lên</p>
              <p className="ant-upload-hint">Hỗ trợ PDF, DOC, DOCX, XLS, XLSX. Tối đa 20MB mỗi file.</p>
            </Upload.Dragger>

            {attachments.length > 0 && (
              <div style={{ marginTop: 8 }}>
                {attachments.map((a, idx) => (
                  <div
                    key={`${a.fileUrl}-${idx}`}
                    style={{ display: 'flex', alignItems: 'center', gap: 8, padding: '4px 0' }}
                  >
                    <PaperClipOutlined />
                    <a href={a.fileUrl} target="_blank" rel="noreferrer" style={{ flex: 1 }}>
                      {a.fileName}
                    </a>
                    <span style={{ color: '#999', fontSize: 12 }}>
                      {(a.fileSize / 1024).toFixed(0)} KB
                    </span>
                    <Button
                      type="link"
                      danger
                      size="small"
                      onClick={() => setAttachments((prev) => prev.filter((_, i) => i !== idx))}
                    >
                      Xóa
                    </Button>
                  </div>
                ))}
              </div>
            )}
          </Card>

          <div style={{ marginTop: 24, textAlign: 'right', borderTop: '1px solid #f0f0f0', paddingTop: 16 }}>
            <Space>
              <Button onClick={() => navigate('/periodic-metrics')}>Hủy</Button>
              <Button
                type="primary"
                icon={<SaveOutlined />}
                loading={submitting}
                onClick={() => form.submit()}
              >
                Lưu chỉ tiêu
              </Button>
            </Space>
          </div>
        </Form>
      </Card>
    </div>
  )
}
