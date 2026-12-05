// The stunt park's tracks: felt-ribbon roads floating over the park, built piece by piece (see trackgeo.js).
// Speeds to design for: cars leave the start at 0, run 45 to 65 m/s on the straights and up to 80 maxed out.
// Crests bend at a radius of about speed^2 / 15 before a car takes off over them, loops want 30+ m/s going in.

// Far out past the countryside (and any bigger world to come), well beyond the camera's reach from town.
export const PARK = { x: 0, z: 12000, y: 0 };

export const STUNT_TRACKS = {
  loom: {
    name: 'Loop-de-Loom',
    at: [PARK.x + 300, 26, PARK.z - 520], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 130 },
      { t: 'T', ang: -70, r: 190, bank: 14 },
      { t: 'S', len: 50 },
      // a hill whose top throws fast cars into the air
      { t: 'S', len: 70, pitch: 10 },
      { t: 'S', len: 70, pitch: -10 },
      { t: 'S', len: 70, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 90, pad: true },
      { t: 'L', r: 14, shift: 15 },
      { t: 'S', len: 60 },
      { t: 'T', ang: 150, r: 55, bank: 24 },
      { t: 'CP' },
      // run-up, kicker, a gap, and a long landing that levels out
      { t: 'S', len: 70 },
      { t: 'S', len: 30, pitch: 6 },
      { t: 'G', len: 22, v: 38 },
      { t: 'S', len: 120, pitch: 0 },
      { t: 'S', len: 40 },
      // whoops
      { t: 'S', len: 30, pitch: 6 },
      { t: 'S', len: 30, pitch: -6 },
      { t: 'S', len: 30, pitch: 6 },
      { t: 'S', len: 30, pitch: -6 },
      { t: 'S', len: 30, pitch: 0 },
      { t: 'CP' },
      { t: 'T', ang: -110, r: 90, bank: 30 },
      { t: 'S', len: 100 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  }
};
