import { system } from '@/constants/system'

export function SalonBrand({ className }: { className: string }) {
    return (
        <div className={className}>
            <svg
                viewBox="0 0 40 40"
                width="26"
                height="26"
                aria-hidden="true"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
            >
                <path d="M20 37C10 27 9 16 20 2c11 14 10 25 0 35ZM17 37C5 34 1 24 2 13c11 4 16 13 15 24Zm6 0c12-3 16-13 15-24-11 4-16 13-15 24Z" />
            </svg>
            {system.applicationName}
        </div>
    )
}
