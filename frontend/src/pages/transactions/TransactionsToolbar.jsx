import { useState } from 'react'
import Icon from '../../components/ui/Icon.jsx'
import { useToast } from '../../components/ui/ToastContext.jsx'
import { downloadExport } from './csv.js'
import ImportModal from './ImportModal.jsx'

/** CSV export of the current filters and CSV import. */
export default function TransactionsToolbar({ filters, onImported }) {
  const toast = useToast()
  const [exporting, setExporting] = useState(false)
  const [importing, setImporting] = useState(false)

  async function exportCsv() {
    setExporting(true)
    try {
      await downloadExport(filters)
    } catch (err) {
      toast.error(err.message)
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
          onImported={(count) => {
            toast.success(`Імпортовано операцій: ${count}`)
            setImporting(false)
            onImported()
          }}
        />
      )}
    </div>
  )
}
