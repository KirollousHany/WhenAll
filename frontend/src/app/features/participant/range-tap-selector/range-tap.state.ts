import { TimeRange } from '../public-room.models';

export const BLOCK_STEP_MINUTES = 30;

export type PointVisualState = 'idle' | 'anchor' | 'solo' | 'start' | 'mid' | 'end';

// Finite State Machine pattern: eliminates tangled boolean flags for thumb-friendly 30-minute range selection.
// States: Idle (pendingAnchor === null) <-> SelectingEnd (pendingAnchor !== null).
export class RangeTapState {
  private readonly _blocks = new Set<number>();
  private _pendingAnchor: number | null = null;

  constructor(
    public readonly minMinute: number,
    public readonly maxMinute: number,
    initialBlocks: readonly number[] = []
  ) {
    for (const m of initialBlocks) {
      if (this.isValidBlock(m)) {
        this._blocks.add(m);
      }
    }
  }

  get pendingAnchor(): number | null {
    return this._pendingAnchor;
  }

  getBlocks(): number[] {
    return [...this._blocks].sort((a, b) => a - b);
  }

  getRanges(): TimeRange[] {
    const sorted = this.getBlocks();
    if (sorted.length === 0) {
      return [];
    }

    const ranges: TimeRange[] = [];
    let start = sorted[0];
    let end = sorted[0] + BLOCK_STEP_MINUTES;

    for (let i = 1; i < sorted.length; i++) {
      const m = sorted[i];
      if (m === end) {
        end = m + BLOCK_STEP_MINUTES;
      } else {
        ranges.push({ startMinute: start, endMinute: end });
        start = m;
        end = m + BLOCK_STEP_MINUTES;
      }
    }
    ranges.push({ startMinute: start, endMinute: end });
    return ranges;
  }

  tapPoint(pointMinute: number): void {
    if (
      pointMinute < this.minMinute ||
      pointMinute > this.maxMinute ||
      pointMinute % BLOCK_STEP_MINUTES !== 0
    ) {
      return;
    }

    if (this._pendingAnchor === null) {
      if (this.isPointInsideAnyRange(pointMinute)) {
        this.removeRangeContainingPoint(pointMinute);
      } else {
        this._pendingAnchor = pointMinute;
      }
      return;
    }

    const anchor = this._pendingAnchor;
    this._pendingAnchor = null;

    if (anchor === pointMinute) {
      // Double-tapping the same button cancels the pending start cleanly.
      return;
    }

    const low = Math.min(anchor, pointMinute);
    const high = Math.max(anchor, pointMinute);
    for (let m = low; m < high; m += BLOCK_STEP_MINUTES) {
      if (this.isValidBlock(m)) {
        this._blocks.add(m);
      }
    }
  }

  removeRange(range: TimeRange): void {
    for (let m = range.startMinute; m < range.endMinute; m += BLOCK_STEP_MINUTES) {
      this._blocks.delete(m);
    }
  }

  clearAll(): void {
    this._blocks.clear();
    this._pendingAnchor = null;
  }

  getPointState(pointMinute: number): PointVisualState {
    if (this._pendingAnchor === pointMinute) {
      return 'anchor';
    }

    const hasBefore = this._blocks.has(pointMinute - BLOCK_STEP_MINUTES);
    const hasAfter = this._blocks.has(pointMinute);

    if (hasBefore && hasAfter) {
      return 'mid';
    }
    if (hasAfter && !hasBefore) {
      return 'start';
    }
    if (hasBefore && !hasAfter) {
      return 'end';
    }
    return 'idle';
  }

  private isValidBlock(blockStartMinute: number): boolean {
    return (
      blockStartMinute >= this.minMinute &&
      blockStartMinute < this.maxMinute &&
      blockStartMinute % BLOCK_STEP_MINUTES === 0
    );
  }

  private isPointInsideAnyRange(pointMinute: number): boolean {
    return (
      this._blocks.has(pointMinute) || this._blocks.has(pointMinute - BLOCK_STEP_MINUTES)
    );
  }

  private removeRangeContainingPoint(pointMinute: number): void {
    const target = this.getRanges().find(
      (r) => pointMinute >= r.startMinute && pointMinute <= r.endMinute
    );
    if (target) {
      this.removeRange(target);
    }
  }
}
