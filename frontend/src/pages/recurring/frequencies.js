export const FREQUENCIES = [
  { value: 'Monthly', label: 'Щомісяця' },
  { value: 'Weekly', label: 'Щотижня' },
]

export const frequencyLabel = (value) => FREQUENCIES.find((f) => f.value === value)?.label ?? value
