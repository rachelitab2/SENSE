// Formatos de números y fechas compartidos por las pantallas (es-DO, pesos dominicanos).

export const dinero = new Intl.NumberFormat('es-DO', { style: 'currency', currency: 'DOP' })

export const cantidadFormato = new Intl.NumberFormat('es-DO', { maximumFractionDigits: 3 })

export const fechaHora = new Intl.DateTimeFormat('es-DO', { dateStyle: 'medium', timeStyle: 'short' })

/**
 * Subtotal de una línea redondeado a 2 decimales (mitad hacia arriba), igual que la base
 * de datos. Usa enteros (milésimas × centavos) para evitar errores de coma flotante.
 */
export function subtotalLinea(cantidad, precio) {
  const milesimas = Math.round(Number(cantidad) * 1000)
  const centavos = Math.round(Number(precio) * 100)
  return Math.floor((milesimas * centavos + 500) / 1000) / 100
}
