import { checkGlbFile } from '../glbCheck';

function makeFile(bytes: number[], name: string, size?: number): File {
  const file = new File([new Uint8Array(bytes)], name, { type: 'model/gltf-binary' });
  if (size !== undefined) Object.defineProperty(file, 'size', { value: size });
  return file;
}

const GLB_V2 = [0x67, 0x6c, 0x54, 0x46, 0x02, 0x00, 0x00, 0x00, 0x70, 0x00, 0x00, 0x00, 0x2a, 0x2a];

describe('checkGlbFile', () => {
  it('từ chối đuôi .gltf', async () => {
    const r = await checkGlbFile(makeFile(GLB_V2, 'model.gltf'));
    expect(r.ok).toBe(false);
    if (!r.ok) expect(r.error).toMatch(/\.glb/);
  });

  it('từ chối file > 50 MB', async () => {
    const r = await checkGlbFile(makeFile(GLB_V2, 'big.glb', 51 * 1024 * 1024));
    expect(r.ok).toBe(false);
    if (!r.ok) expect(r.error).toMatch(/50 MB/);
  });

  it('chấp nhận glTF 2.0 nhị phân', async () => {
    const r = await checkGlbFile(makeFile(GLB_V2, 'Nang-Tam.GLB'));
    expect(r).toEqual({ ok: true });
  });

  it('từ chối glTF version 1', async () => {
    const v1 = [...GLB_V2];
    v1[4] = 0x01;
    const r = await checkGlbFile(makeFile(v1, 'old.glb'));
    expect(r.ok).toBe(false);
  });

  it('từ chối file zip (PK..)', async () => {
    const zip = [0x50, 0x4b, 0x03, 0x04, 0x14, 0x00, 0x00, 0x00, 0x08, 0x00, 0x00, 0x00];
    const r = await checkGlbFile(makeFile(zip, 'fake.glb'));
    expect(r.ok).toBe(false);
  });
});
