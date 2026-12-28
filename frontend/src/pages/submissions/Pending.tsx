import React, { useState } from 'react'
import { Card, Button, Space, Typography, Alert } from 'antd'
import { ReloadOutlined } from '@ant-design/icons'
import { useNavigate } from 'react-router-dom'
import type { SubmissionDto, PageRequestDto } from '../../types/workflow'
import { getPendingSubmissions } from '../../api/workflow'
import { getApiErrorMessage } from '../../hooks/useApiError'
import { useList } from '../../hooks/useCRUD'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable } from '../../components/common/DataTable'
import { submissionColumns } from './columns'
import { useSubmissionRowActions } from './useSubmissionRowActions'

const { Title } = Typography

/**
 * Hồ sơ chờ duyệt — backend lọc theo DataScope:
 * Tỉnh (2) và TW (1) đều thấy status=1 (chờ duyệt) và status=2 (chờ công bố) trong phạm vi địa bàn.
 */
export const SubmissionPending: React.FC = () => {
  const navigate = useNavigate()
  const { isDataScope } = useAuth()
  const [paging, setPaging] = useState<PageRequestDto>({ page: 1, pageSize: 10 })

  const { data, isLoading, isError, error, refetch } = useList(['submissions', 'pending'], getPendingSubmissions, paging)
  const { actionColumn, rejectModal } = useSubmissionRowActions()

  const hint = isDataScope(1)
    ? 'Hồ sơ chờ duyệt và chờ công bố trên toàn quốc — Trung ương có thể duyệt, từ chối hoặc công bố trực tiếp.'
    : isDataScope(2)
      ? 'Hồ sơ chờ duyệt và chờ công bố thuộc tỉnh — Tỉnh có thể duyệt, từ chối hoặc công bố trực tiếp.'
      : 'Cấp Xã không có hồ sơ cần duyệt.'

  return (
    <div>
      <Card style={{ marginBottom: 16 }}>
        <Space style={{ width: '100%', justifyContent: 'space-between' }}>
          <Title level={4} style={{ margin: 0 }}>
            Chờ duyệt
          </Title>
          <Button icon={<ReloadOutlined />} onClick={() => refetch()} />
        </Space>
        <Alert type="info" showIcon message={hint} style={{ marginTop: 12 }} />
        {isError && (
          <Alert
            type="error"
            showIcon
            message="Không tải được danh sách chờ duyệt"
            description={getApiErrorMessage(error)}
            style={{ marginTop: 12 }}
          />
        )}
      </Card>

      <DataTable<SubmissionDto>
        rowKey="id"
        columns={[...submissionColumns, actionColumn]}
        dataSource={data?.data?.items ?? []}
        loading={isLoading}
        pagination={{
          current: paging.page ?? 1,
          pageSize: paging.pageSize ?? 10,
          total: data?.data?.totalCount ?? 0,
        }}
        onChange={(p) => setPaging({ page: p.current ?? 1, pageSize: p.pageSize ?? 10 })}
        onRow={(r) => ({ onClick: () => navigate(`/submissions/${r.id}`), style: { cursor: 'pointer' } })}
      />

      {rejectModal}
    </div>
  )
}
