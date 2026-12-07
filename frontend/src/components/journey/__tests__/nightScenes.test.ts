import { NIGHT_SCENES, SCENES, nightColor } from '../journeyScenes';

describe('bản đêm của Hành trình', () => {
  it('nightColor làm tối, ngả lam và giữ alpha', () => {
    expect(nightColor('#FFFFFF')).toBe('#6a76a1');
    expect(nightColor('#00000014')).toBe('#0e101c14');
    expect(nightColor('url(#x)')).toBe('url(#x)');
  });

  it('đủ 8 cảnh, cùng hình với bản ngày, mặt trời thành trăng', () => {
    expect(NIGHT_SCENES).toHaveLength(SCENES.length);
    NIGHT_SCENES.forEach((n, i) => {
      expect(n.far.ys).toBe(SCENES[i].far.ys);
      expect(n.sun.fill).toBe('#F1EAD6');
    });
  });
});
