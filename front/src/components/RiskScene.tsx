import { useEffect, useRef } from 'react'
import * as THREE from 'three'

export type RiskBar = { id: string; label: string; score: number; color: string }

export function hasWebGL(): boolean {
  try { return !!document.createElement('canvas').getContext('webgl2') } catch { return false }
}

// 3D "risk landscape": one column per student, height = risk score. Decorative; the table remains the source of truth.
export default function RiskScene({ bars }: { bars: RiskBar[] }) {
  const host = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const el = host.current
    if (!el || !hasWebGL()) return
    const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches
    const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true })
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2))
    el.appendChild(renderer.domElement)
    const scene = new THREE.Scene()
    const camera = new THREE.PerspectiveCamera(45, 1, 0.1, 100)
    scene.add(new THREE.AmbientLight(0xffffff, 0.7))
    const light = new THREE.DirectionalLight(0xffffff, 1.2); light.position.set(5, 10, 6); scene.add(light)
    const group = new THREE.Group(); scene.add(group)
    const cols = Math.ceil(Math.sqrt(Math.max(bars.length, 1)))
    const geo = new THREE.BoxGeometry(0.7, 1, 0.7)
    const mats: THREE.Material[] = []
    bars.forEach((b, i) => {
      const mat = new THREE.MeshStandardMaterial({ color: b.color }); mats.push(mat)
      const m = new THREE.Mesh(geo, mat)
      const h = Math.max(b.score, 2) / 20
      m.scale.y = h
      m.position.set((i % cols) - cols / 2, h / 2, Math.floor(i / cols) - cols / 2)
      group.add(m)
    })
    camera.position.set(cols * 1.3 + 3, cols * 1.2 + 3, cols * 1.3 + 3); camera.lookAt(0, 1, 0)
    const resize = () => { const w = el.clientWidth, h = el.clientHeight; renderer.setSize(w, h); camera.aspect = w / h; camera.updateProjectionMatrix() }
    resize()
    const ro = new ResizeObserver(resize); ro.observe(el)
    let raf = 0
    const tick = () => { if (!reduce) group.rotation.y += 0.004; renderer.render(scene, camera); raf = requestAnimationFrame(tick) }
    tick()
    return () => { cancelAnimationFrame(raf); ro.disconnect(); geo.dispose(); mats.forEach(m => m.dispose()); renderer.dispose(); renderer.domElement.remove() }
  }, [bars])
  return <div ref={host} className="risk-scene" role="img" aria-label={bars.map(b => `${b.label}: ${b.score}`).join(', ')} />
}
