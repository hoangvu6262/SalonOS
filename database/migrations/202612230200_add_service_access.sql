INSERT INTO public.features(code,display_key,is_toggleable) VALUES
 ('services','features.services',true), ('availability','features.availability',true);
INSERT INTO public.permissions(code,feature_code,display_key)
 SELECT code,split_part(code,'.',1),'permissions.' || code
 FROM unnest(ARRAY['services.view','services.manage','services.manage_branch',
   'availability.view_own','availability.view_branch','availability.manage']) AS codes(code);
INSERT INTO public.organization_features(organization_id,feature_code,is_enabled)
 SELECT o.id,f.code,true FROM public.organizations o CROSS JOIN public.features f
 WHERE f.code IN ('services','availability');
WITH granted AS (
 INSERT INTO public.role_permissions(organization_id,role_id,permission_code)
 SELECT r.organization_id,r.id,p.code FROM public.roles r CROSS JOIN public.permissions p
 WHERE r.is_active AND r.template_code='ceo' AND p.feature_code IN ('services','availability')
 AND NOT EXISTS (SELECT 1 FROM public.permissions old
   WHERE old.feature_code NOT IN ('services','availability') AND NOT EXISTS (
     SELECT 1 FROM public.role_permissions rp WHERE rp.organization_id=r.organization_id
     AND rp.role_id=r.id AND rp.permission_code=old.code))
 RETURNING organization_id,role_id
)
UPDATE public.roles r SET version=r.version+1 FROM granted g
 WHERE r.organization_id=g.organization_id AND r.id=g.role_id;
