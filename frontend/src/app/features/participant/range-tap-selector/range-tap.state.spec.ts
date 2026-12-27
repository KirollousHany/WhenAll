import { RangeTapState } from './range-tap.state';

const M = (hour: number, minute = 0) => hour * 60 + minute;

describe('RangeTapState (30-minute slots)', () => {
  it('selects start then end and stores 30-minute blocks between them', () => {
    const state = new RangeTapState(M(17), M(23)); // 5:00 PM to 11:00 PM

    state.tapPoint(M(17, 0)); // 5:00 PM
    expect(state.pendingAnchor).toBe(M(17, 0));

    state.tapPoint(M(18, 30)); // 6:30 PM
    expect(state.pendingAnchor).toBeNull();
    expect(state.getBlocks()).toEqual([M(17, 0), M(17, 30), M(18, 0)]);
    expect(state.getRanges()).toEqual([{ startMinute: M(17, 0), endMinute: M(18, 30) }]);
  });

  it('swaps automatically when end time is tapped before start time', () => {
    const state = new RangeTapState(M(17), M(23));

    state.tapPoint(M(20, 0)); // 8:00 PM
    state.tapPoint(M(18, 30)); // 6:30 PM

    expect(state.getBlocks()).toEqual([M(18, 30), M(19, 0), M(19, 30)]);
    expect(state.getRanges()).toEqual([{ startMinute: M(18, 30), endMinute: M(20, 0) }]);
  });

  it('cancels the pending selection when tapping the same button twice', () => {
    const state = new RangeTapState(M(17), M(23));

    state.tapPoint(M(18, 30));
    expect(state.pendingAnchor).toBe(M(18, 30));

    state.tapPoint(M(18, 30));
    expect(state.pendingAnchor).toBeNull();
    expect(state.getBlocks()).toEqual([]);
  });

  it('handles a range whose end is the last point-in-time button', () => {
    const state = new RangeTapState(M(17), M(23));

    state.tapPoint(M(22, 0)); // 10:00 PM
    state.tapPoint(M(23, 0)); // 11:00 PM (last button)

    expect(state.getBlocks()).toEqual([M(22, 0), M(22, 30)]);
    expect(state.getRanges()).toEqual([{ startMinute: M(22, 0), endMinute: M(23, 0) }]);
    expect(state.getPointState(M(22, 0))).toBe('start');
    expect(state.getPointState(M(22, 30))).toBe('mid');
    expect(state.getPointState(M(23, 0))).toBe('end');
  });

  it('removes an existing contiguous range when tapping inside it while idle', () => {
    const state = new RangeTapState(M(17), M(23), [
      M(17, 0),
      M(17, 30),
      M(20, 0),
      M(20, 30)
    ]);

    state.tapPoint(M(17, 30));

    expect(state.getBlocks()).toEqual([M(20, 0), M(20, 30)]);
    expect(state.getRanges()).toEqual([{ startMinute: M(20, 0), endMinute: M(21, 0) }]);
  });
});
