import { useEffect, useId, useState } from 'react';
import { getGameOptions } from './api';

const DURATION_PRESETS = [15, 20, 25, 30, 35, 45, 60, 90, 120, 150, 180];

export function RoundCountPicker({
  value,
  onChange,
  durationSeconds = 120,
  onDurationChange,
  disabled = false,
}: {
  value: number;
  onChange: (value: number) => void;
  durationSeconds?: number;
  onDurationChange?: (seconds: number) => void;
  disabled?: boolean;
}) {
  const countId = useId();
  const durationId = useId();
  const [options, setOptions] = useState<{
    minimumRounds: number;
    maximumRounds: number;
    minimumRoundDurationSeconds: number;
    maximumRoundDurationSeconds: number;
  }>();
  const [error, setError] = useState('');
  const [retry, setRetry] = useState(0);
  useEffect(() => {
    const controller = new AbortController();
    setError('');
    getGameOptions(controller.signal).then(setOptions).catch(failure => {
      if (!controller.signal.aborted) setError(failure.message);
    });
    return () => controller.abort();
  }, [retry]);

  const durationChoices = options
    ? Array.from(new Set([
        ...DURATION_PRESETS.filter(
          seconds => seconds >= options.minimumRoundDurationSeconds && seconds <= options.maximumRoundDurationSeconds,
        ),
        durationSeconds,
      ])).sort((a, b) => a - b)
    : [durationSeconds];

  return <div className="round-count-picker">
    <div className="picker-field">
      <label htmlFor={countId}>Rounds</label>
      <select id={countId} value={value} disabled={disabled || !options}
        onChange={event => onChange(Number(event.target.value))}>
        {options ? Array.from({ length: options.maximumRounds - options.minimumRounds + 1 }, (_, index) => {
          const count = options.minimumRounds + index;
          return <option key={count} value={count}>{count} {count === 1 ? 'round' : 'rounds'}</option>;
        }) : <option value={value}>{value} rounds</option>}
      </select>
    </div>
    {onDurationChange && <div className="picker-field">
      <label htmlFor={durationId}>Round length</label>
      <select id={durationId} value={durationSeconds} disabled={disabled || !options}
        onChange={event => onDurationChange(Number(event.target.value))}>
        {durationChoices.map(seconds =>
          <option key={seconds} value={seconds}>{seconds} seconds</option>)}
      </select>
    </div>}
    {!onDurationChange && <p className="fine-print">{durationSeconds} seconds per round</p>}
    {error && <p className="error" role="alert">{error} <button className="text-button" onClick={() => setRetry(retry + 1)}>Retry options</button></p>}
  </div>;
}
