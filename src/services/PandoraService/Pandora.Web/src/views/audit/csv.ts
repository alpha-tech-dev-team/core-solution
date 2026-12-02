import { MIME_TYPE } from '@shared/api/http'

export interface CsvColumn<T> {
  title: string
  value: (row: T) => string
}

const CSV_DELIMITER = ';'
const CSV_ROW_SEPARATOR = '\r\n'
const CSV_BOM = '\uFEFF'
const CSV_QUOTE = '"'
const CSV_QUOTED_QUOTE = '""'
const CSV_ESCAPE_TARGET = /[";\r\n]/u
const CSV_QUOTE_PATTERN = /"/gu

function escapeCell(value: string): string {
  if (!CSV_ESCAPE_TARGET.test(value)) return value

  return `${CSV_QUOTE}${value.replace(CSV_QUOTE_PATTERN, CSV_QUOTED_QUOTE)}${CSV_QUOTE}`
}

function toRow<T>(columns: readonly CsvColumn<T>[], row: T): string {
  return columns.map((column) => escapeCell(column.value(row))).join(CSV_DELIMITER)
}

export function buildCsv<T>(columns: readonly CsvColumn<T>[], rows: readonly T[]): string {
  const header = columns.map((column) => escapeCell(column.title)).join(CSV_DELIMITER)
  const body = rows.map((row) => toRow(columns, row))

  return [header, ...body].join(CSV_ROW_SEPARATOR)
}

export function downloadCsv(filename: string, content: string): void {
  const blob = new Blob([CSV_BOM, content], { type: MIME_TYPE.CSV })
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')

  link.href = url
  link.download = filename
  link.click()

  URL.revokeObjectURL(url)
}
