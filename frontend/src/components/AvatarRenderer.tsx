'use client';

/**
 * AvatarRenderer 3D component for ViTale Chat system.
 * Renders a 3D avatar with lips-sync, idle animations, lighting, and orbit controls.
 * Uses React Three Fiber + @react-three/drei.
 *
 * Requirements: 1 (3D Canvas), 13 (3D Model Rendering)
 */

import React, { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { Canvas, useFrame } from '@react-three/fiber';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import { OrbitControls, useGLTF, useProgress } from '@react-three/drei';
import * as THREE from 'three';
import { LipsSyncEngine } from '@/lib/lipsSyncEngine';
import { ErrorBoundary } from '@/components/ErrorBoundary';
import { tr } from '@/lib/i18n';
import { useLanguage } from '@/context/LanguageContext';
import { DEFAULT_MODEL_URL as AVATAR_MODEL_URL } from '@/lib/defaultModel';
import { HatMark } from '@/components/site/HatMark';
import { useLoaderTicker } from '@/components/site/BrandLoader';

/** Shape key khẩu hình trong nangtam.glb — xoay vòng ngẫu nhiên khi nhân vật đang "nói". */
const VISEME_TARGETS = ['Mouth_A,E,I', 'Mouth_O', 'Mouth_U', 'Mouth_C,D,N,S,T,X,Y,Z', 'Mouth_L', 'Mouth_CH,J,SH', 'Mouth_TH'];

/** Trộn trọng số shape key của animation với khẩu hình nói (hàm ngoài component để mutate mảng của three.js). */
function blendInfluence(infl: number[], idx: number, value: number, blend: number) {
  infl[idx] = infl[idx] * (1 - blend) + value * blend;
}

type LookState = { q: THREE.Quaternion; e: THREE.Euler; prevHead: THREE.Quaternion; prevNeck: THREE.Quaternion };

/** Cộng hướng nhìn vào tư thế animation (hệ trục cục bộ của xương Head: +x cúi, +y quay). */
function applyLookOffset(rig: Rig, st: LookState, yaw: number, pitch: number) {
  if (rig.head) {
    st.prevHead.setFromEuler(st.e.set(pitch * 0.75, yaw * 0.75, 0));
    rig.head.quaternion.multiply(st.prevHead);
  }
  if (rig.neck) {
    st.prevNeck.setFromEuler(st.e.set(pitch * 0.25, yaw * 0.25, 0));
    rig.neck.quaternion.multiply(st.prevNeck);
  }
}

function undoLookOffset(rig: Rig, st: LookState) {
  if (rig.head) rig.head.quaternion.multiply(st.q.copy(st.prevHead).invert());
  if (rig.neck) rig.neck.quaternion.multiply(st.q.copy(st.prevNeck).invert());
}

type Rig = { head: THREE.Object3D | null; neck: THREE.Object3D | null; face: THREE.Mesh | null; visemes: number[] };

/** Cử chỉ một lần (clip trong nangtam.glb: Hello = vẫy tay, No = chắp tay chào). `id` đổi = phát lại. */
export type AvatarGesture = { name: 'hello' | 'no'; id: number };

// ──────────────────────────────────────────────────────────────────────────────
// Inner avatar mesh component (rendered inside Canvas)
// ──────────────────────────────────────────────────────────────────────────────

interface AvatarMeshProps {
  modelUrl: string;
  lipsSyncEngine: LipsSyncEngine | null;
  animationTag: 'idle' | 'talking';
  onLoaded: (scene: THREE.Object3D) => void;
  onError: (err: Error) => void;
  lookX?: number;
  lookY?: number;
  modelScale?: number;
  modelPositionY?: number;
  gesture?: AvatarGesture | null;
}

function AvatarMesh({ modelUrl, lipsSyncEngine, animationTag, onLoaded, onError, lookX = 0, lookY = 0, modelScale = 2.0, modelPositionY = -1.2, gesture = null }: AvatarMeshProps) {
  const { scene, animations } = useGLTF(modelUrl, true) as {
    scene: THREE.Object3D;
    animations: THREE.AnimationClip[];
  };
  const mixerRef = useRef<THREE.AnimationMixer | null>(null);
  const idleActionRef = useRef<THREE.AnimationAction | null>(null);
  const talkingActionRef = useRef<THREE.AnimationAction | null>(null);
  const gestureActionsRef = useRef<Partial<Record<AvatarGesture['name'], THREE.AnimationAction>>>({});
  const bobRef = useRef(0);
  const groupRef = useRef<THREE.Group>(null);
  const headLookRef = useRef({ yaw: 0, pitch: 0 });
  const hasInitialized = useRef(false);
  const lookOffset = useRef({
    q: new THREE.Quaternion(), e: new THREE.Euler(),
    // Offset đã cộng ở frame trước — gỡ ra trước khi mixer cập nhật để không bị cộng dồn
    // (xương không có keyframe trong clip sẽ giữ nguyên giá trị cũ).
    prevHead: new THREE.Quaternion(), prevNeck: new THREE.Quaternion(),
  });
  const visemeRef = useRef({ weights: new Map<number, number>(), target: -1, nextAt: 0, blend: 0 });
  // useFrame trong R3F cache callback qua ref, nhưng ref's `.current` được update
  // ngay sau mỗi lần commit (useLayoutEffect, trước frame kế) để useFrame LUÔN đọc prop mới nhất.
  // Tránh được stale closure khi animationTag đổi liên tục (idle↔talking).
  const animationTagRef = useRef(animationTag);
  useLayoutEffect(() => { animationTagRef.current = animationTag; }, [animationTag]);

  // Xương đầu (nhìn theo chuột) và lưới có shape key (khẩu hình khi nói).
  const rigRef = useRef<Rig>({ head: null, neck: null, face: null, visemes: [] });
  useEffect(() => {
    let head: THREE.Object3D | null = null;
    let neck: THREE.Object3D | null = null;
    let face: THREE.Mesh | null = null;
    scene?.traverse((o) => {
      if (!head && o.name === 'Head') head = o;
      if (!neck && o.name === 'Neck') neck = o;
      const m = o as THREE.Mesh;
      if (!face && m.isMesh && m.morphTargetDictionary && m.morphTargetInfluences) face = m;
    });
    const dict = (face as THREE.Mesh | null)?.morphTargetDictionary ?? {};

    // Ưu tiên: tìm viseme theo tên (Mouth_A,E,I, Mouth_O, …) — khớp với
    // VISEME_TARGETS. Nếu dict rỗng (model không expose tên morph qua
    // morphTargetDictionary — vd. nangtam.glb stores tên ở mesh.extras.targetNames
    // mà three.js không tự đọc), fallback dùng indices 2-13 (mouth_*) của
    // nangtam.glb để avatar vẫn mấp máy miệng khi nói.
    let visemes = VISEME_TARGETS.map((n) => dict[n]).filter((i): i is number => i !== undefined);
    const faceMesh = face as THREE.Mesh | null;
    if (faceMesh) {
      // DEBUG tạm — in ra để verify
      console.log('[AvatarRenderer] face mesh:', faceMesh.name, 'dictKeys:', Object.keys(dict).length, 'inflLen:', faceMesh.morphTargetInfluences?.length, 'visemes:', visemes);
    }
    if (visemes.length === 0 && faceMesh) {
      // Indices theo nangtam.glb mesh.extras.targetNames:
      //   0..1  Eye_Blink.L/R
      //   2..13 Mouth_*(o_o), Mouth_O, Mouth_A,E,I, Mouth_C,D,N,S,T,X,Y,Z,
      //          Mouth_TH, Mouth_L, Mouth_CH,J,SH, Mouth_U, Mouth_:), Mouth_:D,
      //          Mouth_D:, Mouth_:
      //   14..21 EyeBow_Up/Angry/Sad/Down .L/R
      const MOUTH_INDICES = [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13];
      const infl = faceMesh.morphTargetInfluences;
      visemes = MOUTH_INDICES.filter((i) => !!infl && i < infl.length);
    }

    rigRef.current = { head: head as THREE.Object3D | null, neck: neck as THREE.Object3D | null, face: face as THREE.Mesh | null, visemes };
  }, [scene]);

  // Compute scale and position ONCE when loaded to avoid jitter on re-renders
  useEffect(() => {
    if (scene && !hasInitialized.current) {
      hasInitialized.current = true;

      // 1. Trigger loaded callback
      onLoaded(scene);
    }
  }, [scene, onLoaded]);

  // Set up animation mixer
  useEffect(() => {
    if (!scene || !animations || animations.length === 0) return;

    try {
      const mixer = new THREE.AnimationMixer(scene);
      mixerRef.current = mixer;

      // Find idle and talking animations by name convention
      const idleClip = animations.find(
        (a) => a.name.toLowerCase().includes('idle') || a.name.toLowerCase().includes('breathing')
      ) ?? animations[0];

      const talkingClip = animations.find(
        (a) => a.name.toLowerCase().includes('talk') || a.name.toLowerCase().includes('speak')
      );

      if (idleClip) {
        idleActionRef.current = mixer.clipAction(idleClip);
        idleActionRef.current.setLoop(THREE.LoopRepeat, Infinity);
        idleActionRef.current.play();
      }

      if (talkingClip) {
        talkingActionRef.current = mixer.clipAction(talkingClip);
        talkingActionRef.current.setLoop(THREE.LoopRepeat, Infinity);
      }

      // Cử chỉ một lần: phát xong tự trả về idle.
      const findClip = (key: string) => animations.find((a) => a.name.toLowerCase().includes(key));
      const gestures: Partial<Record<AvatarGesture['name'], THREE.AnimationAction>> = {};
      for (const [name, key] of [['hello', 'hello'], ['no', 'no']] as const) {
        const clip = findClip(key);
        if (!clip) continue;
        const action = mixer.clipAction(clip);
        action.setLoop(THREE.LoopOnce, 1);
        action.clampWhenFinished = true;
        gestures[name] = action;
      }
      gestureActionsRef.current = gestures;

      const onFinished = (e: { action: THREE.AnimationAction }) => {
        if (!Object.values(gestureActionsRef.current).includes(e.action)) return;
        e.action.fadeOut(0.35);
        idleActionRef.current?.reset().fadeIn(0.35).play();
      };
      mixer.addEventListener('finished', onFinished);

      return () => {
        mixer.removeEventListener('finished', onFinished);
        mixer.stopAllAction();
        mixer.uncacheRoot(scene);
      };
    } catch (e) {
      console.error('[AvatarMesh] Failed to setup animations:', e);
      mixerRef.current = null;
    }
  }, [scene, animations]);

  // Switch between idle and talking animations
  useEffect(() => {
    if (!mixerRef.current) return;

    try {
      if (animationTag === 'talking' && talkingActionRef.current) {
        idleActionRef.current?.fadeOut(0.3);
        talkingActionRef.current.reset().fadeIn(0.3).play();
      } else {
        talkingActionRef.current?.fadeOut(0.3);
        if (idleActionRef.current) {
          idleActionRef.current.reset().fadeIn(0.3).play();
        }
      }
    } catch (e) {
      console.warn('[AvatarMesh] Failed to switch animations:', e);
    }
  }, [animationTag]);

  // Phát cử chỉ khi `gesture.id` đổi (vẫy tay lúc mở chat, chạm vào nhân vật…)
  useEffect(() => {
    if (!gesture || !mixerRef.current) return;
    const action = gestureActionsRef.current[gesture.name];
    if (!action) return;
    try {
      idleActionRef.current?.fadeOut(0.25);
      talkingActionRef.current?.fadeOut(0.25);
      action.reset().setEffectiveWeight(1).fadeIn(0.25).play();
    } catch (e) {
      console.warn('[AvatarMesh] Failed to play gesture:', e);
    }
  }, [gesture]);

  // Update animation mixer and lips-sync every frame
  useFrame((state, delta) => {
    undoLookOffset(rigRef.current, lookOffset.current);
    try {
      mixerRef.current?.update(delta);
    } catch (e) {
      // Catch and disable mixer if it crashes during render loop
      console.warn('[AvatarMesh] Animation mixer update failed:', e);
      mixerRef.current = null;
    }

    const rig = rigRef.current;
    const t = state.clock.elapsedTime;
    const damping = Math.min(delta * 4, 1);

    // ── Nhìn theo chuột: xoay XƯƠNG ĐẦU (không nghiêng cả người).
    //    Chuột sang phải → quay mặt sang phải; chuột xuống → cúi xuống; chuột lên → ngước lên.
    const targetYaw = lookX * 0.45 + Math.sin(t * 0.6) * 0.02;
    const targetPitch = lookY * 0.22 + Math.sin(t * 0.83) * 0.012;
    headLookRef.current.yaw += (targetYaw - headLookRef.current.yaw) * damping;
    headLookRef.current.pitch += (targetPitch - headLookRef.current.pitch) * damping;
    const { yaw, pitch } = headLookRef.current;
    applyLookOffset(rig, lookOffset.current, yaw, pitch);

    const talking = animationTagRef.current === 'talking';

    // ── Khẩu hình khi đang trả lời: đổi viseme ngẫu nhiên mỗi ~0.1s, chuyển mượt.
    const vis = visemeRef.current;
    vis.blend += ((talking ? 1 : 0) - vis.blend) * Math.min(delta * 6, 1);
    const infl = rig.face?.morphTargetInfluences;
    if (infl && rig.visemes.length) {
      if (talking && t >= vis.nextAt) {
        // Thỉnh thoảng khép miệng (-1) để nhịp nói tự nhiên hơn.
        vis.target = Math.random() < 0.18 ? -1 : rig.visemes[Math.floor(Math.random() * rig.visemes.length)];
        vis.nextAt = t + 0.08 + Math.random() * 0.1;
      }
      const k = Math.min(delta * 18, 1);
      for (const idx of rig.visemes) {
        const cur = vis.weights.get(idx) ?? 0;
        const goal = talking && idx === vis.target ? 0.55 + Math.random() * 0.25 : 0;
        const next = cur + (goal - cur) * k;
        vis.weights.set(idx, next);
        // Trộn với giá trị animation (idle/gesture) theo mức "đang nói".
        blendInfluence(infl, idx, next, vis.blend);
      }
    }

    if (groupRef.current) {
      // Thân chỉ xoay rất nhẹ theo chuột.
      groupRef.current.rotation.y = yaw * 0.18;
      groupRef.current.rotation.x = 0;
      // Nhún nhẹ theo nhịp nói.
      bobRef.current += ((talking ? 1 : 0) - bobRef.current) * Math.min(delta * 3, 1);
      groupRef.current.position.y = modelPositionY + Math.abs(Math.sin(t * 4.2)) * 0.012 * bobRef.current;
      groupRef.current.rotation.z = Math.sin(t * 2.1) * 0.012 * bobRef.current;
    }
  });

  if (!scene) return null;

  return (
    <group ref={groupRef} position={[0, modelPositionY, 0]}>
      {/*
        Adjusted scale to look good on the full height canvas without being terrifyingly huge.
      */}
      <primitive object={scene} scale={modelScale} />
    </group>
  );
}

/** Ánh sáng môi trường dựng sẵn (không tải HDR từ mạng) — giống chế độ Material Preview của Blender. */
function applyStudioEnvironment(gl: THREE.WebGLRenderer, scene: THREE.Scene, intensity = 0.5) {
  const pmrem = new THREE.PMREMGenerator(gl);
  scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
  scene.environmentIntensity = intensity;
  pmrem.dispose();
}

// ──────────────────────────────────────────────────────────────────────────────
// Loading / Error fallbacks
// ──────────────────────────────────────────────────────────────────────────────

/** V3-15: màn chờ model — nét nón tự vẽ + % tải THẬT từ loader của three (drei `useProgress`); quá 20 s ⇒ mời thử lại. */
function ModelLoading({ label, resetKey, onRetry }: { label: string; resetKey: number; onRetry: () => void }) {
  const { language } = useLanguage();
  const t = tr(language).pageMeta;
  const { progress } = useProgress();
  const { slow } = useLoaderTicker(1, resetKey);
  const pct = Math.round(progress);
  return (
    // Đặt ở phần trên khung (chỗ đầu nhân vật) để khung chat / gợi ý phía dưới không che.
    <div role="status" aria-live="polite" className="absolute inset-x-0 top-[4%] md:top-[14%] z-[5] flex flex-col items-center gap-2 px-4 pointer-events-none">
      <HatMark size={64} />
      <p className="rounded-full bg-white/85 px-3 py-1 text-sm text-muc shadow-sm backdrop-blur-sm dark:bg-[#2A2320]/85 dark:text-kem">
        {label} <span className="tabular-nums text-nau-go dark:text-kem/70">{t.progress.replace('{p}', String(pct))}</span>
      </p>
      <div className="h-0.5 w-32 overflow-hidden rounded-full bg-vang-non/30" aria-hidden="true">
        <div className="h-full bg-hong-sen transition-[width] duration-300" style={{ width: `${pct}%` }} />
      </div>
      {slow && (
        <div className="pointer-events-auto mt-1 flex max-w-[15rem] md:max-w-xs flex-col items-center gap-2 rounded-2xl bg-white/85 px-4 py-3 text-center text-xs text-muc shadow-sm backdrop-blur-sm dark:bg-[#2A2320]/85 dark:text-kem">
          <p>{t.slow}</p>
          <button type="button" onClick={onRetry}
            className="min-h-11 rounded-full border border-muc/20 bg-white px-5 text-sm font-semibold text-muc focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
            {t.retry}
          </button>
        </div>
      )}
    </div>
  );
}

// ──────────────────────────────────────────────────────────────────────────────
// Main AvatarRenderer component (exported)
// ──────────────────────────────────────────────────────────────────────────────

interface AvatarRendererProps {
  cameraPosition?: [number, number, number];
  lipsSyncEngine: LipsSyncEngine | null;
  animationTag: 'idle' | 'talking';
  onAvatarLoaded?: (scene: THREE.Object3D) => void;
  isPaused?: boolean;
  modelUrl?: string;
  lookX?: number;
  lookY?: number;
  modelScale?: number;
  modelPositionY?: number;
  cameraDistance?: number;
  gesture?: AvatarGesture | null;
  /** Chữ hiện dưới nét vẽ khi đang tải model (mặc định "Đang mời Nàng Tấm tới…"). */
  loadingLabel?: string;
}

export default function AvatarRenderer({
  lipsSyncEngine,
  animationTag,
  onAvatarLoaded,
  isPaused = false,
  modelUrl,
  lookX = 0,
  lookY = 0,
  modelScale = 2.0,
  modelPositionY = -1.2,
  cameraDistance = 3,
  gesture = null,
  loadingLabel,
}: AvatarRendererProps) {
  const { language } = useLanguage();
  const ta = tr(language).avatar;
  const [modelError, setModelError] = useState<string | null>(null);
  const [webglSupported, setWebglSupported] = useState(true);
  const [retryKey, setRetryKey] = useState(0);
  const urlToUse = modelUrl || AVATAR_MODEL_URL;
  const loadKey = `${urlToUse}#${retryKey}`;
  const [loadedKey, setLoadedKey] = useState<string | null>(null);

  // Check WebGL support
  useEffect(() => {
    const canvas = document.createElement('canvas');
    const gl = canvas.getContext('webgl') || canvas.getContext('experimental-webgl');
    if (!gl) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- phát hiện WebGL — chỉ làm được trên trình duyệt
      setWebglSupported(false);
    }
  }, []);

  const handleModelError = (err: Error) => {
    console.error('[AvatarRenderer] Model load error:', err.message);
    setModelError(err.message);
  };

  const handleModelLoaded = React.useCallback((scene: THREE.Object3D) => {
    setModelError(null);
    setLoadedKey(loadKey);
    onAvatarLoaded?.(scene);
  }, [onAvatarLoaded, loadKey]);

  if (!webglSupported) {
    return (
      <div className="avatar-fallback w-full h-full flex items-center justify-center text-center p-4" role="alert">
        <div>
          <p>⚠️ {ta.noWebgl}</p>
          <p>{ta.useModernBrowser}</p>
        </div>
      </div>
    );
  }

  return (
    <div className="w-full h-full" role="group" aria-label={ta.label}>
      {modelError && (
        <div className="avatar-error-overlay absolute inset-0 z-50 flex flex-col items-center justify-center bg-black/50 backdrop-blur-sm text-white">
          <p className="font-bold text-lg mb-2">⚠️ {ta.loadFailed}</p>
          <p className="error-detail text-sm text-white/80 mb-4">{modelError}</p>
          <button
            className="retry-btn px-4 py-2 bg-emerald-600 rounded-lg hover:bg-emerald-500 font-bold"
            onClick={() => { setModelError(null); setRetryKey((k) => k + 1); }}
          >
            {ta.retry}
          </button>
        </div>
      )}

      {!modelError && loadedKey !== loadKey && (
        <ModelLoading label={loadingLabel ?? ta.loading} resetKey={retryKey} onRetry={() => setRetryKey((k) => k + 1)} />
      )}

      <Canvas
        key={retryKey}
        camera={{ position: [0, 0, cameraDistance], fov: 50, near: 0.1, far: 100 }}
        frameloop={isPaused ? 'never' : 'always'}
        style={{ width: '100%', height: '100%' }}
        gl={{ antialias: true, alpha: true, powerPreference: 'high-performance' }}
        onCreated={({ gl, scene }) => {
          applyStudioEnvironment(gl, scene, 0.5);
          // Tone mapping trung tính: giữ đúng màu vải/da như trong Blender (ACES làm bệt màu hồng).
          gl.toneMapping = THREE.NeutralToneMapping;
          // Handle context loss gracefully - just log and show error
          const canvas = gl.domElement;
          canvas.addEventListener('webglcontextlost', (e) => {
            e.preventDefault();
            console.warn('[AvatarRenderer] WebGL context lost.');
            setTimeout(() => setModelError(ta.graphicsError), 100);
          });
        }}
      >
        {/* Simple lights - no HDR environment to avoid GPU overload */}
        {/* Ánh sáng: môi trường studio + nắng ấm phía trước + viền hồng phía sau */}
        <hemisphereLight args={['#FFF7E3', '#E8C96A', 0.3]} />
        <directionalLight position={[2, 4, 3]} intensity={0.8} color="#FFF1DA" />
        <directionalLight position={[0, 2.5, -3]} intensity={0.35} color="#FCE8EF" />

        {/* Avatar */}
        <ErrorBoundary 
          fallback={null}
          onError={(err) => {
            console.error('[AvatarRenderer] ErrorBoundary caught error:', err);
            // This allows us to show the error overlay instead of crashing
            setTimeout(() => setModelError(ta.missingModel), 0);
          }}
        >
          <React.Suspense fallback={null}>
            <AvatarMesh
              modelUrl={urlToUse}
              lipsSyncEngine={lipsSyncEngine}
              animationTag={animationTag}
              onLoaded={handleModelLoaded}
              onError={handleModelError}
              lookX={lookX}
              lookY={lookY}
              modelScale={modelScale}
              modelPositionY={modelPositionY}
              gesture={gesture}
            />
          </React.Suspense>
        </ErrorBoundary>

        {/* Orbit controls fixed so user cannot drag the camera, creating a cinematic feel */}
        <OrbitControls
          enablePan={false}
          enableZoom={false}
          enableRotate={false}
          target={[0, 0, 0]}
        />
      </Canvas>
    </div>
  );
}

// Preload model for faster initial render
if (typeof window !== 'undefined') {
  useGLTF.preload(AVATAR_MODEL_URL, true);
}


