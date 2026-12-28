import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Button, Spin, Typography } from 'antd'
import { ArrowRightOutlined, ReloadOutlined } from '@ant-design/icons'
import type { CaptchaResponse } from '../../types/api'

export interface SlideCaptchaValue {
  captchaId: string
  captchaAnswer: string
}

interface SlideCaptchaProps {
  captcha: CaptchaResponse | null
  loading?: boolean
  onRefresh: () => void
  onChange: (value: SlideCaptchaValue) => void
}

const TRACK_HEIGHT = 46
const FALLBACK_TRACK_WIDTH = 280
const FALLBACK_THUMB_WIDTH = 40
const CAPTCHA_SCENE_HEIGHT = 48
const SLOT_TOP_RATIO = 6 / CAPTCHA_SCENE_HEIGHT
const SLOT_HEIGHT_RATIO = 36 / CAPTCHA_SCENE_HEIGHT

const DOT_GRID_BACKGROUND =
  'radial-gradient(circle, rgba(100, 116, 139, 0.28) 1px, transparent 1.2px)'

// Mảnh ghép jigsaw thuần SVG (dùng chung cho cả ô khuyết lẫn mảnh ghép kéo)
const JIGSAW_PATH =
  'M4 10 L13 10 C13 4.5 23 4.5 23 10 L32 10 L32 16 C38.5 16 38.5 26 32 26 L32 34 L4 34 Z'

const SLOT_RECT_PATTERN = /<rect\b[^>]*stroke-dasharray="[^"]*"[^>]*\/>/

const parseCaptchaScene = (svg?: string | null): { src: string; targetX: number | null } => {
  if (!svg) return { src: '', targetX: null }
  const match = svg.match(SLOT_RECT_PATTERN)
  if (!match) {
    return {
      src: `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`,
      targetX: null,
    }
  }
  const xAttr = match[0].match(/\bx="([\d.]+)"/)
  const parsedX = xAttr ? Number.parseFloat(xAttr[1]) : Number.NaN
  const cleanedSvg = svg.replace(match[0], '')
  return {
    src: `data:image/svg+xml;charset=utf-8,${encodeURIComponent(cleanedSvg)}`,
    targetX: Number.isFinite(parsedX) ? parsedX : null,
  }
}

export const SlideCaptcha: React.FC<SlideCaptchaProps> = ({
  captcha,
  loading = false,
  onRefresh,
  onChange,
}) => {
  const trackRef = useRef<HTMLDivElement | null>(null)
  const offsetRef = useRef(0)
  const draggingRef = useRef(false)
  const startClientXRef = useRef(0)
  const startOffsetRef = useRef(0)
  const captchaRef = useRef(captcha)
  const onChangeRef = useRef(onChange)

  const [offset, setOffset] = useState(0)
  const [dragging, setDragging] = useState(false)

  useEffect(() => {
    captchaRef.current = captcha
    onChangeRef.current = onChange
  })

  const trackWidth = captcha?.trackWidth ?? FALLBACK_TRACK_WIDTH
  const thumbWidth = captcha?.thumbWidth ?? FALLBACK_THUMB_WIDTH
  const maxOffset = Math.max(0, trackWidth - thumbWidth)

  const calcOffset = useCallback((clientX: number) => {
    const el = trackRef.current
    const current = captchaRef.current
    if (!el || !current) return offsetRef.current
    const rect = el.getBoundingClientRect()
    if (rect.width <= 0) return offsetRef.current
    const scale = current.trackWidth / rect.width
    const delta = (clientX - startClientXRef.current) * scale
    const max = Math.max(0, current.trackWidth - current.thumbWidth)
    return Math.min(Math.max(startOffsetRef.current + delta, 0), max)
  }, [])

  const beginDrag = useCallback((clientX: number) => {
    if (!captchaRef.current || draggingRef.current) return
    draggingRef.current = true
    startClientXRef.current = clientX
    startOffsetRef.current = offsetRef.current
    setDragging(true)
  }, [])

  const moveDrag = useCallback(
    (clientX: number) => {
      if (!draggingRef.current) return
      const next = calcOffset(clientX)
      offsetRef.current = next
      setOffset(next)
    },
    [calcOffset]
  )

  const endDrag = useCallback(
    (clientX?: number) => {
      if (!draggingRef.current) return
      draggingRef.current = false
      setDragging(false)
      let finalOffset = offsetRef.current
      if (clientX !== undefined) {
        finalOffset = calcOffset(clientX)
        offsetRef.current = finalOffset
        setOffset(finalOffset)
      }
      const current = captchaRef.current
      if (current) {
        onChangeRef.current({
          captchaId: current.captchaId,
          captchaAnswer: String(Math.round(finalOffset)),
        })
      }
    },
    [calcOffset]
  )

  useEffect(() => {
    if (!dragging) return
    const handleMouseMove = (e: MouseEvent) => moveDrag(e.clientX)
    const handleMouseUp = (e: MouseEvent) => endDrag(e.clientX)
    window.addEventListener('mousemove', handleMouseMove)
    window.addEventListener('mouseup', handleMouseUp)
    return () => {
      window.removeEventListener('mousemove', handleMouseMove)
      window.removeEventListener('mouseup', handleMouseUp)
    }
  }, [dragging, moveDrag, endDrag])

  const handleMouseDown = (e: React.MouseEvent<HTMLDivElement>) => {
    if (e.button !== 0) return
    e.preventDefault()
    beginDrag(e.clientX)
  }

  const handleTouchStart = (e: React.TouchEvent<HTMLDivElement>) => {
    const touch = e.touches[0]
    if (!touch) return
    beginDrag(touch.clientX)
  }

  const handleTouchMove = (e: React.TouchEvent<HTMLDivElement>) => {
    const touch = e.touches[0]
    if (!touch) return
    moveDrag(touch.clientX)
  }

  const handleTouchEnd = (e: React.TouchEvent<HTMLDivElement>) => {
    const touch = e.changedTouches[0]
    endDrag(touch ? touch.clientX : undefined)
  }

  const scene = useMemo(() => parseCaptchaScene(captcha?.backgroundSvg), [captcha?.backgroundSvg])
  const backgroundSrc = scene.src
  const slotLeftPercent =
    scene.targetX !== null && trackWidth > 0 ? (scene.targetX / trackWidth) * 100 : null

  const thumbWidthPercent = (thumbWidth / trackWidth) * 100
  const thumbLeftPercent = (offset / trackWidth) * 100
  const progressPercent = Math.min(100, thumbLeftPercent + thumbWidthPercent)
  const showHint = Boolean(captcha) && !loading && !dragging && offset === 0

  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 8, width: '100%' }}>
      <div
        ref={trackRef}
        style={{
          position: 'relative',
          flex: 1,
          maxWidth: 320,
          height: TRACK_HEIGHT,
          borderRadius: 10,
          overflow: 'hidden',
          background: `#F4F7FC ${DOT_GRID_BACKGROUND} 0 0 / 8px 8px`,
          border: '1px solid #CBD5E1',
          boxShadow: 'inset 0 1px 3px rgba(15, 23, 42, 0.06)',
          boxSizing: 'border-box',
          userSelect: 'none',
          touchAction: 'none',
        }}
      >
        {captcha && backgroundSrc ? (
          <img
            src={backgroundSrc}
            alt=""
            draggable={false}
            style={{
              position: 'absolute',
              inset: 0,
              width: '100%',
              height: '100%',
              objectFit: 'fill',
              pointerEvents: 'none',
            }}
          />
        ) : null}

        {/* Lớp dot-grid mảnh phủ trên nền để tạo chiều sâu */}
        <div
          aria-hidden
          style={{
            position: 'absolute',
            inset: 0,
            background: `${DOT_GRID_BACKGROUND} 0 0 / 8px 8px`,
            opacity: 0.55,
            pointerEvents: 'none',
          }}
        />

        {loading || !captcha ? (
          <div
            style={{
              position: 'absolute',
              inset: 0,
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
            }}
          >
            {loading ? (
              <Spin size="small" />
            ) : (
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                Không tải được captcha
              </Typography.Text>
            )}
          </div>
        ) : null}

        {captcha && !loading ? (
          <div
            aria-hidden
            style={{
              position: 'absolute',
              top: 0,
              bottom: 0,
              left: 0,
              width: `${progressPercent}%`,
              background: 'rgba(59, 130, 246, 0.14)',
              transition: dragging ? 'none' : 'width 0.15s ease',
              pointerEvents: 'none',
              zIndex: 1,
            }}
          />
        ) : null}

        {captcha && !loading && slotLeftPercent !== null ? (
          <svg
            aria-hidden
            viewBox="0 0 40 36"
            preserveAspectRatio="none"
            style={{
              position: 'absolute',
              top: `${SLOT_TOP_RATIO * 100}%`,
              height: `${SLOT_HEIGHT_RATIO * 100}%`,
              left: `${slotLeftPercent}%`,
              width: `${thumbWidthPercent}%`,
              overflow: 'visible',
              pointerEvents: 'none',
              zIndex: 1,
            }}
          >
            <defs>
              <filter id="jigsaw-slot-inset" x="-20%" y="-20%" width="140%" height="140%">
                <feOffset dx="0" dy="1" in="SourceAlpha" result="off" />
                <feGaussianBlur in="off" stdDeviation="1.2" result="blur" />
                <feComposite in="SourceAlpha" in2="blur" operator="arithmetic" k2="-1" k3="1" result="diff" />
                <feFlood floodColor="#0f172a" floodOpacity="0.22" />
                <feComposite in2="diff" operator="in" result="innerShadow" />
                <feComposite in="SourceGraphic" in2="innerShadow" operator="over" />
              </filter>
            </defs>
            <path
              d={JIGSAW_PATH}
              fill="rgba(59, 130, 246, 0.16)"
              stroke="rgba(255, 255, 255, 0.95)"
              strokeWidth={1.6}
              strokeDasharray="4 3"
              strokeLinejoin="round"
              filter="url(#jigsaw-slot-inset)"
            />
          </svg>
        ) : null}

        {captcha && !loading ? (
          <div
            style={{
              position: 'absolute',
              inset: 0,
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              fontSize: 12.5,
              fontWeight: 500,
              letterSpacing: 0.1,
              color: '#475569',
              opacity: showHint ? 0.85 : 0,
              transition: 'opacity 0.2s ease',
              pointerEvents: 'none',
              zIndex: 1,
            }}
          >
            Kéo mảnh ghép vào ô trống
          </div>
        ) : null}

        {captcha && !loading ? (
          <div
            role="slider"
            aria-label="Kéo mảnh ghép vào ô trống"
            aria-valuemin={0}
            aria-valuemax={Math.round(maxOffset)}
            aria-valuenow={Math.round(offset)}
            onMouseDown={handleMouseDown}
            onTouchStart={handleTouchStart}
            onTouchMove={handleTouchMove}
            onTouchEnd={handleTouchEnd}
            onTouchCancel={handleTouchEnd}
            onDragStart={(e) => e.preventDefault()}
            style={{
              position: 'absolute',
              top: `${SLOT_TOP_RATIO * 100}%`,
              height: `${SLOT_HEIGHT_RATIO * 100}%`,
              left: `${thumbLeftPercent}%`,
              width: `${thumbWidthPercent}%`,
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              color: '#ffffff',
              cursor: dragging ? 'grabbing' : 'grab',
              touchAction: 'none',
              transition: dragging ? 'none' : 'left 0.15s ease',
              filter: dragging
                ? 'drop-shadow(0 3px 6px rgba(15, 23, 42, 0.32))'
                : 'drop-shadow(0 2px 3px rgba(15, 23, 42, 0.22))',
              zIndex: 2,
            }}
          >
            <svg
              aria-hidden
              viewBox="0 0 40 36"
              preserveAspectRatio="none"
              style={{
                position: 'absolute',
                inset: 0,
                width: '100%',
                height: '100%',
                overflow: 'visible',
                pointerEvents: 'none',
              }}
            >
              <defs>
                <linearGradient id="jigsaw-piece-grad" x1="0" y1="0" x2="1" y2="1">
                  <stop offset="0%" stopColor="#93C5FD" stopOpacity="0.92" />
                  <stop offset="100%" stopColor="#3B82F6" stopOpacity="0.88" />
                </linearGradient>
              </defs>
              <path
                d={JIGSAW_PATH}
                fill="url(#jigsaw-piece-grad)"
                stroke="rgba(255, 255, 255, 0.95)"
                strokeWidth={1.5}
                strokeLinejoin="round"
              />
            </svg>
            <ArrowRightOutlined
              style={{
                position: 'relative',
                fontSize: 16,
                color: '#ffffff',
                pointerEvents: 'none',
                filter: 'drop-shadow(0 1px 1px rgba(15, 23, 42, 0.25))',
              }}
            />
          </div>
        ) : null}
      </div>

      <Button
        icon={<ReloadOutlined />}
        onClick={onRefresh}
        loading={loading}
        disabled={loading}
        title="Làm mới captcha"
        aria-label="Làm mới captcha"
        style={{
          width: TRACK_HEIGHT,
          height: TRACK_HEIGHT,
          padding: 0,
          flexShrink: 0,
          borderRadius: 10,
          background: 'rgba(255, 255, 255, 0.8)',
          borderColor: '#CBD5E1',
          boxShadow: '0 1px 2px rgba(15, 23, 42, 0.06)',
          backdropFilter: 'blur(4px)',
          color: '#475569',
        }}
      />
    </div>
  )
}
