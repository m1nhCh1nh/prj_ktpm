export type SlotKey = 'cpu' | 'mainboard' | 'ram' | 'vga' | 'psu' | 'storage' | 'case' | 'cooler'

export interface PcBuildSlot { slot: SlotKey; label: string; required: boolean; step: number }

export interface PcPart {
  productId: number
  slot: SlotKey
  name: string
  price: number
  stockQuantity: number
  imageUrl: string | null
  socket: string | null
  memoryType: string | null
  wattage: number | null
  powerDraw: number | null
  hasIntegratedGraphics: boolean | null
  capacityGb: number | null
}

export type PcBuildSelection = Partial<Record<`${SlotKey}Id`, number | null>>

export interface PcBuildLine { slot: SlotKey; label: string; productId: number; name: string; price: number; stockQuantity: number; imageUrl: string | null }
export interface PcBuildIssue { severity: 'error' | 'warning'; slot: SlotKey | null; message: string }

export interface PcBuildPreview {
  components: PcBuildLine[]
  totalPrice: number
  estimatedPower: number
  recommendedPsu: number
  isComplete: boolean
  isCompatible: boolean
  issues: PcBuildIssue[]
  selection: PcBuildSelection
}

export interface SavedPcBuild {
  id: number
  buildName: string
  totalPrice: number
  createdAt: string
  components: PcBuildLine[]
  selection: PcBuildSelection
}

export interface AddonOption { code: string; name: string; description: string; price: number }

export interface ProductPriceQuote {
  productId: number
  basePrice: number
  addonSurcharge: number
  unitPrice: number
  addonServicesSummary: string | null
  selectedAddons: AddonOption[]
}

/** Giá trị widget dịch vụ trả ra; khớp tham số `addon` của nút thêm vào giỏ (TV3). */
export interface SelectedAddons { codes: string[]; surcharge: number; summary: string }
