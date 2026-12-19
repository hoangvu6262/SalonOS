import { system } from '@/constants/system'
import salonosMark from '@/assets/images/salonos-mark.png'

export function SalonBrand({ className }: { className: string }) {
    return (
        <div className={className}>
            <img src={salonosMark} alt="" aria-hidden="true" />
            {system.applicationName}
        </div>
    )
}
