// The stunt park's tracks: felt-ribbon roads floating over the park, built piece by piece (see trackgeo.js).
// Speeds to design for: cars leave the start at 0, run 45 to 65 m/s on the straights and up to 80 maxed out.
// Crests bend at a radius of about speed^2 / 15 before a car takes off over them, loops want 30+ m/s going in.

// Far out past the countryside (and any bigger world to come), well beyond the camera's reach from town.
export const PARK = { x: 0, z: 12000, y: 0 };

export const STUNT_TRACKS = {
  loom: {
    name: 'Loop-de-Loom',
    rails: false, // open edges: too fast or off line and over you go (loops and wall rides keep theirs)
    at: [PARK.x + 300, 26, PARK.z - 520], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 130, rails: true }, // the start grid keeps its rails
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
      { t: 'G', len: 22, v: 38, hw: 9 },
      { t: 'S', len: 120, pitch: 0, hw: 9 },
      { t: 'S', len: 40 },
      // whoops
      { t: 'S', len: 30, pitch: 6 },
      { t: 'S', len: 30, pitch: -6 },
      { t: 'S', len: 30, pitch: 6 },
      { t: 'S', len: 30, pitch: -6 },
      { t: 'S', len: 30, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 50 }, // settle after the whoops before the last bend
      { t: 'T', ang: -110, r: 90, bank: 30 },
      { t: 'S', len: 100 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  bobbin: {
    name: 'Bobbin Twister',
    rails: false, // open edges: too fast or off line and over you go (loops and wall rides keep theirs)
    at: [PARK.x - 390, 24, PARK.z + 325], yaw: 90, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 120, rails: true }, // the start grid keeps its rails
      { t: 'T', ang: 55, r: 160, bank: 12 },
      { t: 'S', len: 60 },
      { t: 'CP' }, // so a slide off the spiral doesn't mean the start again
      // up a spiral round a giant cotton reel
      { t: 'S', len: 40, pitch: 4.5 },
      { t: 'T', ang: 360, r: 52, bank: 28, deco: 'reel' },
      { t: 'S', len: 40, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 50 },
      // over the lip (fast cars take off) and down the plunge
      { t: 'S', len: 60, pitch: -22 },
      { t: 'S', len: 30 },
      { t: 'S', len: 60, pitch: 0 },
      // two loops back to back
      { t: 'S', len: 60, pad: true },
      { t: 'L', r: 14, shift: 17 },
      { t: 'S', len: 45 },
      { t: 'L', r: 14, shift: 17 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      // a wall ride: a half turn banked nearly on its side
      { t: 'T', ang: -180, r: 46, bank: 62 },
      { t: 'S', len: 70 },
      // two jumps
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 24, v: 40, hw: 9 },
      { t: 'S', len: 90, pitch: 0, hw: 9 },
      { t: 'S', len: 40 },
      { t: 'S', len: 25, pitch: 7 },
      { t: 'G', len: 20, v: 38, hw: 9 },
      { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'CP' },
      { t: 'T', ang: 100, r: 85, bank: 26 },
      { t: 'S', len: 90 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  thimble: {
    name: 'Thimble Thunder',
    rails: false, // open edges: too fast or off line and over you go (loops and wall rides keep theirs)
    at: [PARK.x + 140, 30, PARK.z - 400], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 110, rails: true }, // the start grid keeps its rails
      { t: 'T', ang: 70, r: 140, bank: 16 },
      // up the long ramp to a banked hairpin at the top (over a long crest, with room to brake after it)
      { t: 'S', len: 50, pitch: 10 },
      { t: 'S', len: 150 },
      { t: 'S', len: 100, pitch: 0 },
      { t: 'S', len: 40 },
      { t: 'CP' },
      { t: 'T', ang: -150, r: 70, bank: 30 },
      { t: 'CP' },
      // the ski jump: down a steep slope, up a kicker, over a long gap and onto a slope going down
      { t: 'S', len: 50, pitch: -18 },
      { t: 'S', len: 50 },
      { t: 'S', len: 45, pitch: 8 },
      { t: 'G', len: 36, v: 46, deco: 'thimble', hw: 9 },
      { t: 'S', len: 110, pitch: -9, hw: 9 },
      { t: 'S', len: 60, pitch: 0 },
      // the giant loop
      { t: 'S', len: 60, pad: true },
      { t: 'L', r: 19, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      // a slalom of banked bends
      { t: 'T', ang: 50, r: 70, bank: 24 },
      { t: 'T', ang: -100, r: 70, bank: 24 },
      { t: 'T', ang: 50, r: 70, bank: 24 },
      { t: 'S', len: 50 },
      // stepping stones: two gaps with an island between
      { t: 'S', len: 25, pitch: 6 },
      { t: 'G', len: 18, v: 42, hw: 9 },
      { t: 'S', len: 35, pitch: 6, hw: 9 },
      { t: 'G', len: 18, v: 42, hw: 9 },
      { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'CP' },
      // a wall ride home
      { t: 'T', ang: 180, r: 50, bank: 60 },
      { t: 'S', len: 120 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  pincushion: {
    name: 'Pincushion Peak',
    rails: false,
    at: [PARK.x - 530, 26, PARK.z - 675], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 110, rails: true }, // the start grid keeps its rails
      { t: 'T', ang: 60, r: 150, bank: 14 },
      { t: 'S', len: 60 },
      // up to the peak
      { t: 'S', len: 50, pitch: 9 },
      { t: 'S', len: 140 },
      { t: 'S', len: 90, pitch: 0 },
      { t: 'CP' },
      // the ridge: a thin ribbon of road along the top with nothing either side
      { t: 'S', len: 40, hw: 4.5 },
      { t: 'T', ang: 20, r: 200, bank: 8, hw: 4.5 },
      { t: 'T', ang: -40, r: 200, bank: 8, hw: 4.5 },
      { t: 'T', ang: 20, r: 200, bank: 8, hw: 4.5 },
      { t: 'S', len: 30, hw: 4.5 },
      { t: 'S', len: 30 },
      { t: 'CP' },
      // corkscrew down round a giant pincushion
      { t: 'S', len: 60, pitch: -4 },
      { t: 'T', ang: -450, r: 52, bank: 26, pitch: -4, deco: 'pincushion' },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'S', len: 30 },
      { t: 'CP' },
      // a speed pad into a loop, then a jump
      { t: 'S', len: 50, pad: true },
      { t: 'L', r: 15, shift: 16 },
      { t: 'S', len: 60 },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 26, v: 42, hw: 9 },
      { t: 'S', len: 90, pitch: 0, hw: 9 },
      { t: 'CP' },
      { t: 'S', len: 30 },
      { t: 'T', ang: 120, r: 80, bank: 28 },
      { t: 'S', len: 90 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  button: {
    name: 'Button Bounce',
    rails: false,
    at: [PARK.x - 220, 26, PARK.z - 600], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 110, rails: true }, // the start grid keeps its rails
      // two camel humps: fast cars fly off the tops
      { t: 'S', len: 50, pitch: 12 },
      { t: 'S', len: 50, pitch: -12 },
      { t: 'S', len: 50, pitch: 12 },
      { t: 'S', len: 50, pitch: -12 },
      { t: 'S', len: 50, pitch: 0 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'T', ang: 90, r: 90, bank: 24 },
      // zigzag up the hill: two tight hairpins
      { t: 'S', len: 40, pitch: 4 },
      { t: 'T', ang: -180, r: 38, bank: 28 },
      { t: 'S', len: 60 },
      { t: 'T', ang: 180, r: 38, bank: 28 },
      { t: 'S', len: 50, pitch: 0 },
      { t: 'CP' },
      // hop down a staircase of islands held up by stacks of giant buttons
      { t: 'S', len: 70 },
      { t: 'G', len: 18, v: 40, hw: 9 },
      { t: 'S', len: 32, pitch: 0, deco: 'buttons', hw: 9 },
      { t: 'G', len: 18, v: 40, hw: 9 },
      { t: 'S', len: 32, pitch: 0, deco: 'buttons', hw: 9 },
      { t: 'G', len: 18, v: 40, hw: 9 },
      { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'CP' },
      // ride the wall round, then a loop
      { t: 'T', ang: -180, r: 48, bank: 60 },
      { t: 'S', len: 60, pad: true },
      { t: 'L', r: 16, shift: 17 },
      { t: 'S', len: 50 },
      // over the edge of the hill and down to the last bend
      { t: 'S', len: 50, pitch: -9 },
      { t: 'S', len: 100 },
      { t: 'S', len: 50, pitch: 0 },
      { t: 'S', len: 40 },
      { t: 'T', ang: 90, r: 90, bank: 24 },
      { t: 'S', len: 90 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  }
};
