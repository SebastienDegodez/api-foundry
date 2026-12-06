type OutputOptionProps = {
  className: string;
  checked: boolean;
  name: string;
  hintId: string;
  hint: string;
  hintClassName: string;
};

export const OutputOption = ({ className, checked, name, hintId, hint, hintClassName }: OutputOptionProps) => (
  <label className={className}>
    <input type="checkbox" checked={checked} disabled readOnly aria-describedby={hintId} />
    {' '}<span>
      <span className="name">{name}</span> <span id={hintId} className={hintClassName}>{hint}</span>
    </span>
  </label>
);
