import { errorMessage } from '../../api/client'
import type { TransactionFilter } from '../../api/types'
import { useState } from 'react'
import Icon from '../../components/ui/Icon'
import { useToast } from '../../components/ui/ToastContext'
import { downloadExport } from './csv'
import ImportModal from './ImportModal'

/** CSV export of the current filters and CSV import. */
interface TransactionsToolbarProps {
  filters: TransactionFilter
  onImported: () => void
}

export default function TransactionsToolbar({ filters, onImported }: TransactionsToolbarProps) {
  const toast = useToast()
  const [exporting, setExporting] = useState(false)
  const [importing, setImporting] = useState(false)

  async function exportCsv() {
    setExporting(true)
    try {
      await downloadExport(filters)
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setExporting(false)
    }
  }

  return (
    <div className="row">
      <button type="button" className="btn" onClick={exportCsv} disabled={exporting}>
        <Icon name="download" size={16} /> {exporting ? 'Експорт…' : 'Експорт CSV'}
      </button>
      <button type="button" className="btn" onClick={() => setImporting(true)}>
        <Icon name="upload" size={16} /> Імпорт
      </button>
      {importing && (
        <ImportModal
          onClose={() => setImporting(false)}
          onImported={(count: number) => {
            toast.success(`Імпортовано операцій: ${count}`)
            setImporting(false)
            onImported()
          }}
        />
      )}
    </div>
  )
}
