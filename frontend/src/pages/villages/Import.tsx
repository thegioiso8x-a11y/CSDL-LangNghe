import React, { useEffect, useState } from 'react'
import { Alert, Button, Modal, Select, Space, Steps, Table, Tag, Upload, message } from 'antd'
import type { UploadFile, UploadProps } from 'antd'
import { DownloadOutlined, InboxOutlined } from '@ant-design/icons'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  downloadVillageImportTemplate,
  importVillages,
  previewVillageImport,
} from '../../api/villages'
import type { VillageImportPreviewDto, VillageImportResultDto } from '../../types/entities'
import { getApiErrorMessage } from '../../hooks/useApiError'

const { Dragger } = Upload

interface VillageImportProps {
  open: boolean
  onClose: () => void
}

const modes = [
  { value: 'UPSERT', label: 'UPSERT — Tạo mới hoặc cập nhật' },
  { value: 'INSERT_ONLY', label: 'INSERT_ONLY — Chỉ tạo mới' },
  { value: 'UPDATE_ONLY', label: 'UPDATE_ONLY — Chỉ cập nhật' },
]

/** Modal nhiều bước upload, preview và import danh sách Làng nghề. */
export const VillageImport: React.FC<VillageImportProps> = ({ open, onClose }) => {
  const [fileList, setFileList] = useState<UploadFile[]>([])
  const [importMode, setImportMode] = useState('UPSERT')
  const [preview, setPreview] = useState<VillageImportPreviewDto | null>(null)
  const [result, setResult] = useState<VillageImportResultDto | null>(null)
  const [isUploading, setIsUploading] = useState(false)
  const queryClient = useQueryClient()

  const previewMutation = useMutation({
    mutationFn: () => {
      const file = fileList[0]?.originFileObj
      if (!file) throw new Error('Vui lòng chọn file Excel')
      return previewVillageImport(file, importMode)
    },
    onMutate: () => setIsUploading(true),
    onSuccess: (response) => setPreview(response.data),
    onError: (error: unknown) => message.error(getApiErrorMessage(error)),
    onSettled: () => setIsUploading(false),
  })

  const importMutation = useMutation({
    mutationFn: () => {
      const file = fileList[0]?.originFileObj
      if (!file) throw new Error('Vui lòng chọn file Excel')
      return importVillages(file, importMode)
    },
    onMutate: () => setIsUploading(true),
    onSuccess: (response) => {
      setResult(response.data)
      message.success(response.message || 'Import làng nghề thành công')
      void queryClient.invalidateQueries({ queryKey: ['villages'] })
    },
    onError: (error: unknown) => message.error(getApiErrorMessage(error)),
    onSettled: () => setIsUploading(false),
  })

  useEffect(() => {
    if (!open) {
      setFileList([])
      setImportMode('UPSERT')
      setPreview(null)
      setResult(null)
      setIsUploading(false)
    }
  }, [open])

  const file = fileList[0]?.originFileObj
  const errorRate = preview && preview.totalRows > 0 ? preview.errorRows / preview.totalRows : 0

  const downloadTemplate = async () => {
    try {
      const blob = await downloadVillageImportTemplate()
      const url = URL.createObjectURL(blob)
      const anchor = document.createElement('a')
      anchor.href = url
      anchor.download = 'dslangnghe-template.xlsx'
      anchor.click()
      URL.revokeObjectURL(url)
    } catch (error: unknown) {
      message.error(getApiErrorMessage(error))
    }
  }

  const close = () => {
    setFileList([])
    setPreview(null)
    setResult(null)
    onClose()
  }

  const beforeUpload: UploadProps['beforeUpload'] = (selectedFile) => {
    if (!selectedFile.name.toLowerCase().endsWith('.xlsx')) {
      message.error('Chỉ hỗ trợ file Excel định dạng .xlsx')
      return Upload.LIST_IGNORE
    }
    if (selectedFile.size > 20 * 1024 * 1024) {
      message.error('Kích thước file không được vượt quá 20MB')
      return Upload.LIST_IGNORE
    }
    return false
  }

  const onChange: UploadProps['onChange'] = ({ fileList: nextFileList }) => {
    setFileList(nextFileList)
    setPreview(null)
    setResult(null)
  }

  const onRemove = () => {
    setFileList([])
    setPreview(null)
    setResult(null)
  }

  return (
    <Modal
      title="Import Excel làng nghề"
      open={open}
      width={1050}
      onCancel={close}
      footer={null}
      destroyOnClose
    >
      <Steps
        current={result ? 2 : preview ? 1 : 0}
        items={[{ title: 'Upload file' }, { title: 'Preview' }, { title: 'Hoàn tất' }]}
        style={{ marginBottom: 24 }}
      />
      <Space direction="vertical" size="middle" style={{ width: '100%' }}>
        <Space wrap>
          <Select
            value={importMode}
            onChange={(value: string) => {
              setImportMode(value)
              setPreview(null)
              setResult(null)
            }}
            options={modes}
            style={{ width: 320 }}
          />
          <Button icon={<DownloadOutlined />} onClick={() => void downloadTemplate()}>
            Tải mẫu
          </Button>
        </Space>
        <Dragger
          accept=".xlsx"
          maxCount={1}
          fileList={fileList}
          beforeUpload={beforeUpload}
          onChange={onChange}
          onRemove={onRemove}
        >
          <p className="ant-upload-drag-icon">
            <InboxOutlined />
          </p>
          <p className="ant-upload-text">Kéo thả hoặc bấm để chọn file .xlsx</p>
          <p className="ant-upload-hint">Chỉ nhận .xlsx (dslangnghe.xlsx), tối đa 20MB</p>
        </Dragger>
        <Space>
          <Button
            type="primary"
            onClick={() => previewMutation.mutate()}
            loading={previewMutation.isPending}
            disabled={!file || isUploading}
          >
            Preview
          </Button>
          <Button
            type="primary"
            danger
            onClick={() => importMutation.mutate()}
            loading={importMutation.isPending}
            disabled={!preview || isUploading || errorRate > 0.1}
          >
            Import chính thức
          </Button>
        </Space>
        {preview && (
          <>
            {errorRate > 0.1 && (
              <Alert
                type="error"
                showIcon
                message="File có lỗi vượt ngưỡng 10%. Hệ thống sẽ từ chối import để đảm bảo an toàn."
              />
            )}
            <Alert
              type={preview.errorRows > 0 ? 'warning' : 'success'}
              message={`Tổng: ${preview.totalRows} | Hợp lệ: ${preview.validRows} | Lỗi: ${preview.errorRows}`}
            />
            <Table
              rowKey="rowNumber"
              size="small"
              pagination={{ pageSize: 10 }}
              dataSource={preview.rows}
              rowClassName={(row) => (row.isValid ? '' : 'user-import-error-row')}
              columns={[
                { title: 'Dòng', dataIndex: 'rowNumber', width: 65 },
                {
                  title: 'Mã LN',
                  dataIndex: 'villageCode',
                  width: 100,
                  render: (value: string | null) => (value ? <Tag color="blue">{value}</Tag> : '-'),
                },
                { title: 'Tên làng nghề', dataIndex: 'name', render: (value: string | null) => value || '-' },
                {
                  title: 'Mã xã',
                  dataIndex: 'regionCode',
                  width: 90,
                  render: (value: string | null) => value || '-',
                },
                {
                  title: 'Ngày công nhận',
                  dataIndex: 'recognitionDate',
                  width: 120,
                  render: (value: string | null) => value || '-',
                },
                {
                  title: 'Errors',
                  dataIndex: 'errors',
                  render: (errors: string[]) => (
                    <Space direction="vertical" size={0}>
                      {errors.map((error) => (
                        <Tag color="red" key={error}>
                          {error}
                        </Tag>
                      ))}
                    </Space>
                  ),
                },
              ]}
            />
          </>
        )}
        {result && (
          <Alert
            type="success"
            showIcon
            message="Import hoàn tất"
            description={`Tổng: ${result.totalRows} | Tạo mới: ${result.importedRows} | Cập nhật: ${result.updatedRows} | Lỗi: ${result.errorRows}`}
          />
        )}
      </Space>
    </Modal>
  )
}

export default VillageImport
