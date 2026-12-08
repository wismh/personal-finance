// Shapes of the API's JSON, mirroring the backend DTOs (backend/src/Finance.Api/DTOs).
// Guids and DateOnly values travel as strings; decimals as numbers.

export type Guid = string
/** `yyyy-MM-dd` */
export type IsoDate = string

export type AccountType = 'Cash' | 'DebitCard' | 'CreditCard' | 'Savings'
export type CategoryType = 'Income' | 'Expense'
export type TransactionType = 'Expense' | 'Income' | 'Transfer'
export type RecurrenceFrequency = 'Weekly' | 'Monthly'
export type BudgetStatus = 'Ok' | 'Warning' | 'Exceeded'
export type Granularity = 'Day' | 'Month'
export type TransactionSort = 'Date' | 'Amount'
export type Theme = 'light' | 'dark' | 'system'

export interface UserSettings {
  baseCurrency: string
  timeZone: string
  dateFormat: string
  theme: string
}

export interface User {
  id: Guid
  email: string
  settings: UserSettings
}

export interface AuthResponse {
  accessToken: string
  expiresAt: string
  user: User
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest extends LoginRequest {
  baseCurrency?: string | null
  timeZone?: string | null
}

export interface DemoInfo {
  email: string
  password: string
}

export interface Account {
  id: Guid
  name: string
  type: AccountType
  currency: string
  initialBalance: number
  balance: number
  isArchived: boolean
  hasTransactions: boolean
}

export interface SaveAccountRequest {
  name: string
  type: AccountType
  currency: string
  initialBalance: number
  isArchived?: boolean
}

export interface Category {
  id: Guid
  name: string
  type: CategoryType
  icon: string
  color: string
  isArchived: boolean
}

export interface SaveCategoryRequest {
  name: string
  type?: CategoryType
  icon?: string | null
  color?: string | null
  isArchived?: boolean
}

export type CategoryDeleteOutcome = 'Deleted' | 'Archived' | 'Moved'

export interface DeleteCategoryResult {
  outcome: CategoryDeleteOutcome
  movedTransactions: number
}

export interface Transaction {
  id: Guid
  type: TransactionType
  date: IsoDate
  amount: number
  toAmount: number | null
  accountId: Guid
  accountName: string
  currency: string
  toAccountId: Guid | null
  toAccountName: string | null
  toCurrency: string | null
  categoryId: Guid | null
  categoryName: string | null
  categoryIcon: string | null
  categoryColor: string | null
  description: string | null
  isRecurring: boolean
  createdAt: string
}

export interface SaveTransactionRequest {
  type: TransactionType
  accountId: Guid
  toAccountId: Guid | null
  categoryId: Guid | null
  amount: number
  toAmount: number | null
  date: IsoDate
  description: string | null
}

export interface SaveTransactionResponse {
  transaction: Transaction
  warnings: string[]
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface TransactionFilter {
  from?: IsoDate
  to?: IsoDate
  type?: TransactionType | ''
  accountId?: Guid
  categoryId?: Guid
  search?: string
  sort?: TransactionSort
  desc?: boolean
}

export interface Budget {
  id: Guid
  categoryId: Guid
  categoryName: string
  categoryIcon: string
  categoryColor: string
  limit: number
  spent: number
  remaining: number
  percent: number
  status: BudgetStatus
}

export interface BudgetsResponse {
  month: string
  currency: string
  items: Budget[]
}

export interface DashboardAccount {
  id: Guid
  name: string
  currency: string
  balance: number
  balanceInBase: number | null
  isArchived: boolean
}

export interface Dashboard {
  month: string
  baseCurrency: string
  totalBalance: number
  ratesDate: IsoDate
  missingRates: boolean
  income: number
  expense: number
  net: number
  accounts: DashboardAccount[]
}

export interface ExchangeRate {
  currency: string
  rate: number
  date: IsoDate
  source: string
}

export interface AnalyticsSummary {
  from: IsoDate
  to: IsoDate
  baseCurrency: string
  income: number
  expense: number
  net: number
  totalBalance: number
  transactionCount: number
  missingRates: boolean
}

export interface CategoryBreakdown {
  categoryId: Guid
  name: string
  icon: string
  color: string
  amount: number
  percent: number
  count: number
}

export interface TimeseriesPoint {
  period: IsoDate
  income: number
  expense: number
}

export interface Timeseries {
  granularity: Granularity
  baseCurrency: string
  points: TimeseriesPoint[]
}

export interface TopExpense {
  id: Guid
  date: IsoDate
  amount: number
  currency: string
  amountInBase: number | null
  categoryName: string
  categoryIcon: string
  accountName: string
  description: string | null
}

export interface RecurringTemplate {
  id: Guid
  type: TransactionType
  accountId: Guid
  accountName: string
  currency: string
  categoryId: Guid
  categoryName: string
  categoryIcon: string
  amount: number
  description: string | null
  frequency: RecurrenceFrequency
  startDate: IsoDate
  nextRunDate: IsoDate
  isActive: boolean
}

export interface CsvColumnMapping {
  date: number | null
  amount: number | null
  description: number | null
  category: number | null
  type: number | null
}

export interface ImportPreviewRow {
  rowNumber: number
  date: IsoDate | null
  type: TransactionType | null
  amount: number | null
  description: string | null
  categoryId: Guid | null
  errors: string[]
  isDuplicate: boolean
}

export interface ImportPreview {
  headers: string[]
  delimiter: string
  mapping: CsvColumnMapping
  mappingComplete: boolean
  totalRows: number
  validRows: number
  duplicateRows: number
  rows: ImportPreviewRow[]
}

export interface ImportRowRequest {
  rowNumber: number
  date: IsoDate
  type: TransactionType
  amount: number
  categoryId: Guid
  description: string | null
}

export interface ImportCommitResult {
  imported: number
}

/** RFC 9457 problem details, as the API returns them on errors. */
export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  errors?: Record<string, string[]>
  [key: string]: unknown
}
