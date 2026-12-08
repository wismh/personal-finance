import type { RecurrenceFrequency } from '../../api/types'

export const FREQUENCIES: { value: RecurrenceFrequency; label: string }[] = [
  { value: 'Monthly', label: 'Щомісяця' },
  { value: 'Weekly', label: 'Щотижня' },
]

export const frequencyLabel = (value: RecurrenceFrequency): string => FREQUENCIES.find((f) => f.value === value)?.label ?? value
