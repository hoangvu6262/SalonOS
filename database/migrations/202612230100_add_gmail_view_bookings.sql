INSERT INTO public.permissions (code, feature_code, display_key)
VALUES ('gmail.view_bookings', 'gmail', 'permissions.gmail.view_bookings');

-- Preserve the all-permissions template only where it still holds the entire previous catalog.
WITH granted AS (
    INSERT INTO public.role_permissions (organization_id, role_id, permission_code)
    SELECT r.organization_id, r.id, 'gmail.view_bookings'
    FROM public.roles r
    WHERE r.template_code = 'ceo' AND r.is_active AND NOT EXISTS (
        SELECT 1 FROM public.permissions p
        WHERE p.code <> 'gmail.view_bookings' AND NOT EXISTS (
            SELECT 1 FROM public.role_permissions rp
            WHERE rp.organization_id = r.organization_id AND rp.role_id = r.id AND rp.permission_code = p.code
        )
    )
    RETURNING organization_id, role_id
)
UPDATE public.roles r SET version = r.version + 1
FROM granted g WHERE g.organization_id = r.organization_id AND g.role_id = r.id;
