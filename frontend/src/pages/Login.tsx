import React, { useEffect, useState } from 'react'
import { Card, Form, Input, Button, Typography, message } from 'antd'
import { UserOutlined, LockOutlined } from '@ant-design/icons'
import { useNavigate } from 'react-router-dom'
import { getCaptcha } from '../api/auth'
import { SlideCaptcha } from '../components/auth/SlideCaptcha'
import type { SlideCaptchaValue } from '../components/auth/SlideCaptcha'
import { useAuth } from '../contexts/AuthContext'
import type { CaptchaResponse } from '../types/api'

const { Title, Text } = Typography

export const Login: React.FC = () => {
  const [form] = Form.useForm()
  const [captcha, setCaptcha] = useState<CaptchaResponse | null>(null)
  const [captchaLoading, setCaptchaLoading] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const { login } = useAuth()
  const navigate = useNavigate()

  const fetchCaptcha = async () => {
    setCaptchaLoading(true)
    form.setFieldValue('captchaAnswer', '')
    try {
      const res = await getCaptcha()
      if (res.success && res.data) {
        setCaptcha(res.data)
      } else {
        setCaptcha(null)
        message.error('Không thể tải mã bảo vệ.')
      }
    } catch {
      setCaptcha(null)
      message.error('Lỗi khi tải mã bảo vệ.')
    } finally {
      setCaptchaLoading(false)
    }
  }

  useEffect(() => {
    fetchCaptcha()
  }, [])

  const handleCaptchaChange = (value: SlideCaptchaValue) => {
    form.setFieldValue('captchaAnswer', value.captchaAnswer)
  }

  const onFinish = async (values: {
    username: string
    password: string
    captchaAnswer?: string
  }) => {
    if (!captcha) {
      message.error('Vui lòng làm mới mã bảo vệ.')
      return
    }
    if (!values.captchaAnswer) {
      message.error('Vui lòng kéo thanh trượt để xác thực!')
      return
    }

    setSubmitting(true)
    try {
      await login(values.username, values.password, captcha.captchaId, values.captchaAnswer)
      message.success('Đăng nhập thành công!')
      navigate('/dashboard', { replace: true })
    } catch (err: unknown) {
      const errMsg = err instanceof Error ? err.message : 'Đăng nhập thất bại.'
      message.error(errMsg)
      setCaptcha(null)
      fetchCaptcha()
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div
      style={{
        display: 'flex',
        justifyContent: 'center',
        alignItems: 'center',
        minHeight: '100vh',
        background: 'linear-gradient(135deg, #001529 0%, #003a8c 50%, #1890ff 100%)',
      }}
    >
      <Card
        style={{ width: 420, boxShadow: '0 8px 24px rgba(0,0,0,0.25)', borderRadius: 12 }}
        bordered={false}
      >
        <div style={{ textAlign: 'center', marginBottom: 24 }}>
          <Title level={3} style={{ margin: 0, color: '#001529' }}>
            HỆ THỐNG CSDL LÀNG NGHỀ
          </Title>
          <Text type="secondary">Đăng nhập tài khoản để tiếp tục</Text>
        </div>

        <Form form={form} layout="vertical" onFinish={onFinish} size="large">
          <Form.Item
            name="username"
            rules={[{ required: true, message: 'Vui lòng nhập tên đăng nhập!' }]}
          >
            <Input prefix={<UserOutlined />} placeholder="Tên đăng nhập" autoFocus />
          </Form.Item>

          <Form.Item
            name="password"
            rules={[{ required: true, message: 'Vui lòng nhập mật khẩu!' }]}
          >
            <Input.Password prefix={<LockOutlined />} placeholder="Mật khẩu" />
          </Form.Item>

          <Form.Item label="Mã bảo vệ (Captcha)" required style={{ marginBottom: 8 }}>
            <SlideCaptcha
              key={captcha?.captchaId ?? 'no-captcha'}
              captcha={captcha}
              loading={captchaLoading}
              onRefresh={fetchCaptcha}
              onChange={handleCaptchaChange}
            />
            <Text type="secondary" style={{ display: 'block', marginTop: 6, fontSize: 12 }}>
              Kéo mảnh ghép vào ô khuyết trên thanh trượt để xác thực.
            </Text>
          </Form.Item>

          <Form.Item name="captchaAnswer" hidden>
            <Input />
          </Form.Item>

          <Form.Item style={{ marginTop: 24 }}>
            <Button type="primary" htmlType="submit" loading={submitting} block>
              Đăng nhập
            </Button>
          </Form.Item>
        </Form>
      </Card>
    </div>
  )
}
