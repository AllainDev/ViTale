import { parseCoordinates, checkinVerdict, distanceMeters, provinceCentroid, PROVINCES } from '../parseCoordinates';

describe('parseCoordinates', () => {
  it.each([
    ['21.0287, 105.8524'],
    ['21.0287 105.8524'],
    ['https://www.google.com/maps/@21.0287,105.8524,17z'],
    ['https://maps.google.com/?q=21.0287,105.8524'],
    ['https://www.google.com/maps/search/?api=1&query=21.0287%2C105.8524'],
    ['https://www.google.com/maps/place/X/@21.1,105.9,17z/data=!3m1!4b1!4m6!3m5!1s0x0:0x0!8m2!3d21.0287!4d105.8524'],
  ])('reads %s', (input) => {
    expect(parseCoordinates(input)).toEqual({ lat: 21.0287, lng: 105.8524 });
  });

  it.each([['hello'], [''], ['105.8524, 21.0287'], ['48.85, 2.35'], ['https://example.com']])('rejects %s', (input) => {
    expect(parseCoordinates(input)).toBeNull();
  });
});

describe('checkinVerdict', () => {
  it('uses radius + min(accuracy, 50), accuracy <= 150', () => {
    expect(checkinVerdict(190, 40, 150)).toBe('ok');
    expect(checkinVerdict(210, 100, 150)).toBe('too-far');
    expect(checkinVerdict(10, 151, 150)).toBe('inaccurate');
  });
});

describe('province helpers', () => {
  it('has 34 provinces and Hanoi centroid near Hanoi', () => {
    expect(PROVINCES).toHaveLength(34);
    const c = provinceCentroid('HN')!;
    expect(distanceMeters(c, { lat: 21.0286, lng: 105.8356 })).toBeLessThan(60_000);
  });
});
