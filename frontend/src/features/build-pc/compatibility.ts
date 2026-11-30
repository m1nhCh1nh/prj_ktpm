import type { PcPart, SlotKey } from './types'

export type Selected = Partial<Record<SlotKey, PcPart>>

/** Phụ tải nền (main, RAM, SSD, quạt) — trùng hằng số PcBuild.BasePlatformPower ở backend. */
const BASE_PLATFORM_POWER = 75

export function estimatedLoad(selected: Selected) {
  const cpu = selected.cpu ? selected.cpu.powerDraw ?? 65 : 65
  const vga = selected.vga ? selected.vga.powerDraw ?? 200 : 0
  return cpu + vga + BASE_PLATFORM_POWER
}

/**
 * Lọc nhanh ở giao diện khi chọn linh kiện. Kết quả chính thức vẫn do API /build-pc/preview (Builder) trả về.
 * Trả về lý do không tương thích, hoặc null nếu hợp (hoặc chưa đủ dữ liệu để kết luận).
 */
export function incompatibility(part: PcPart, selected: Selected): string | null {
  const { cpu, mainboard: board, ram } = selected
  switch (part.slot) {
    case 'cpu':
      return board?.socket && part.socket && board.socket !== part.socket ? `Bo mạch chủ đang chọn là socket ${board.socket}` : null
    case 'mainboard':
      if (cpu?.socket && part.socket && cpu.socket !== part.socket) return `CPU đang chọn dùng socket ${cpu.socket}`
      return ram?.memoryType && part.memoryType && ram.memoryType !== part.memoryType ? `RAM đang chọn là ${ram.memoryType}` : null
    case 'ram':
      return board?.memoryType && part.memoryType && board.memoryType !== part.memoryType ? `Bo mạch chủ chỉ nhận ${board.memoryType}` : null
    case 'psu': {
      const load = estimatedLoad(selected)
      return part.wattage !== null && part.wattage < load ? `Không đủ cho mức tiêu thụ ước tính ${load}W` : null
    }
    default:
      return null
  }
}

export function specChips(part: PcPart): string[] {
  const chips: string[] = []
  if (part.socket) chips.push(`Socket ${part.socket}`)
  if (part.memoryType) chips.push(part.memoryType)
  if (part.capacityGb) chips.push(part.capacityGb >= 1000 ? `${part.capacityGb / 1000}TB` : `${part.capacityGb}GB`)
  if (part.slot === 'psu' && part.wattage) chips.push(`${part.wattage}W`)
  if ((part.slot === 'cpu' || part.slot === 'vga') && part.powerDraw) chips.push(`~${part.powerDraw}W`)
  if (part.slot === 'cpu' && part.hasIntegratedGraphics !== null) chips.push(part.hasIntegratedGraphics ? 'Có iGPU' : 'Không iGPU')
  return chips
}
