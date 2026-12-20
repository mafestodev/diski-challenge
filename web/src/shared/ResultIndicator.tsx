type Props = { className: string; state: string; label: string };

export function ResultIndicator({ className, state, label }: Props) {
  return <span className={'result-indicator ' + className + ' ' + state} role="img" aria-label={label} title={label}>
    <span aria-hidden="true">{state === 'is-correct' ? '✓' : state === 'is-wrong' ? '✕' : ''}</span>
  </span>;
}
