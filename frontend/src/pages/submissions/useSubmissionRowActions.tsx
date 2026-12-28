import React, { useState } from 'react'
import { Button, Input, Modal, Popconfirm, Space, message } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { CheckOutlined, CloseOutlined, GlobalOutlined } from '@ant-design/icons'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { SubmissionDto } from '../../types/workflow'
import { approveSubmission, publishSubmission, rejectSubmission } from '../../api/workflow'
import { useAuth } from '../../contexts/AuthContext'
import { PermissionGate } from '../../components/common/PermissionGate'
import { getApiErrorMessage } from '../../hooks/useApiError'

/**
 * Cột "Thao tác" + modal lý do từ chối dùng chung cho danh sách trình duyệt.
 * - TW (DataScope 1) và Tỉnh (DataScope 2) đều được Duyệt / Từ chối (status 1) và Công bố (status 2).
 * - Phạm vi địa bàn do backend kiểm soát; FE chỉ ẩn/hiện theo DataScope + permission.
 */
export const useSubmissionRowActions = (): {
  actionColumn: ColumnsType<SubmissionDto>[number]
  rejectModal: React.ReactNode
} => {
  const queryClient = useQueryClient()
  const { user } = useAuth()
  const [rejectTarget, setRejectTarget] = useState<SubmissionDto | null>(null)
  const [reason, setReason] = useState('')

  const invalidate = () => queryClient.invalidateQueries({ queryKey: ['submissions'] })
  const onError = (err: unknown) => message.error(getApiErrorMessage(err))

  const approveMut = useMutation({
    mutationFn: approveSubmission,
    onSuccess: () => {
      message.success('Đã duyệt hồ sơ')
      invalidate()
    },
    onError,
  })

  const publishMut = useMutation({
    mutationFn: publishSubmission,
    onSuccess: () => {
      message.success('Đã công bố hồ sơ')
      invalidate()
    },
    onError,
  })

  const rejectMut = useMutation({
    mutationFn: rejectSubmission,
    onSuccess: () => {
      message.success('Đã từ chối hồ sơ')
      invalidate()
      setRejectTarget(null)
      setReason('')
    },
    onError,
  })

  const closeReject = () => {
    setRejectTarget(null)
    setReason('')
  }

  const actionColumn: ColumnsType<SubmissionDto>[number] = {
    title: 'Thao tác',
    key: 'actions',
    width: 230,
    render: (_: unknown, r: SubmissionDto) => {
      // Xã (DataScope 3) không có thao tác duyệt/công bố
      const scope = user?.dataScope
      if (scope !== 1 && scope !== 2) return null

      const isPending = r.currentStatus === 1
      const isApproved = r.currentStatus === 2
      if (!isPending && !isApproved) return null

      return (
        <div onClick={(e) => e.stopPropagation()}>
          <Space size="small">
            {isPending && (
              <>
                <PermissionGate permission="VILLAGE.APPROVE">
                  <Popconfirm
                    title="Duyệt hồ sơ này?"
                    okText="Duyệt"
                    cancelText="Hủy"
                    onConfirm={() => approveMut.mutate(r.id)}
                  >
                    <Button size="small" type="primary" icon={<CheckOutlined />} loading={approveMut.isPending}>
                      Duyệt
                    </Button>
                  </Popconfirm>
                </PermissionGate>
                <PermissionGate permission="VILLAGE.APPROVE">
                  <Button size="small" danger icon={<CloseOutlined />} onClick={() => setRejectTarget(r)}>
                    Từ chối
                  </Button>
                </PermissionGate>
              </>
            )}
            {isApproved && (
              <PermissionGate permission="VILLAGE.PUBLISH">
                <Popconfirm
                  title="Công bố hồ sơ này?"
                  okText="Công bố"
                  cancelText="Hủy"
                  onConfirm={() => publishMut.mutate(r.id)}
                >
                  <Button
                    size="small"
                    type="primary"
                    icon={<GlobalOutlined />}
                    loading={publishMut.isPending}
                    style={{ background: '#52c41a' }}
                  >
                    Công bố
                  </Button>
                </Popconfirm>
              </PermissionGate>
            )}
          </Space>
        </div>
      )
    },
  }

  const rejectModal = (
    <Modal
      title={rejectTarget ? `Từ chối hồ sơ #${rejectTarget.id}` : 'Từ chối hồ sơ'}
      open={rejectTarget !== null}
      onCancel={closeReject}
      onOk={() => {
        const trimmed = reason.trim()
        if (!trimmed) {
          message.warning('Vui lòng nhập lý do từ chối')
          return
        }
        if (rejectTarget) rejectMut.mutate({ id: rejectTarget.id, data: { reason: trimmed } })
      }}
      okText="Từ chối"
      okButtonProps={{ danger: true, loading: rejectMut.isPending }}
      cancelText="Hủy"
      destroyOnClose
    >
      <Input.TextArea
        rows={4}
        placeholder="Nhập lý do từ chối"
        value={reason}
        onChange={(e) => setReason(e.target.value)}
      />
    </Modal>
  )

  return { actionColumn, rejectModal }
}
