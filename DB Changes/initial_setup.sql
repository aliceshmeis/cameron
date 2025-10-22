




FIX THE TENANT ID BEFORE RUNNING THIS SCRIPT!!!! -- 'business-wallet'






create or replace function billing_history.insert_tenant_account_history()
 returns trigger
 language plpgsql
as $function$
begin
insert into billing_history.tenant_account_history
(tenant_account_id, tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, 
current_balance, previous_balance, locked_balance, previous_locked_balance , description, balance_limit,	record_guid, is_active,	is_deleted,	
created_date, created_by, tag, parent_id, last_update_date, last_update_by,	is_locked, lock_reason,	deactivate_reason, vat_registration_no, 
payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
VALUES(NEW.id, new.tenant_id, new.currency_id, new.account_status_id, new.account_type_id, new.is_primary, new.account_number, new.last_recharge, 
new.current_balance, new.previous_balance, new.locked_balance, new.previous_locked_balance , new.description, new.balance_limit, new.record_guid, new.is_active, new.is_deleted,	
new.created_date, new.created_by, new.tag, new.parent_id, new.last_update_date, new.last_update_by,	new.is_locked, new.lock_reason,	new.deactivate_reason, new.vat_registration_no, 
new.payment_terms, new.is_update_tracker, new.update_tracker_id, new.is_template, new.threshold); return null;
end
$function$
;

CREATE TABLE if not exists billing.tenant_account (
	id int8 NOT NULL GENERATED ALWAYS AS IDENTITY( INCREMENT BY 1 MINVALUE 1 MAXVALUE 9223372036854775807 START 1 CACHE 1 NO CYCLE),
	tenant_id int8 NOT NULL,
	currency_id int8 NOT NULL,
	account_status_id int8 NOT NULL,
	account_type_id int8 NOT NULL, 
	is_primary bool NOT NULL,
	account_number varchar NOT NULL,
	last_recharge numeric NOT NULL,
	current_balance numeric NOT NULL,
	previous_balance numeric NOT NULL,
	locked_balance numeric NOT NULL,
	previous_locked_balance numeric NOT NULL DEFAULT 0,
	description text NOT NULL,
	balance_limit numeric NOT NULL,
	record_guid uuid NOT NULL,
	is_active bool NOT NULL,
	is_deleted bool NOT NULL,
	created_date timestamp NOT NULL,
	created_by int8 NOT NULL,
	tag varchar NULL,
	parent_id int8 NULL,
	last_update_date timestamp NULL,
	last_update_by int8 NULL, 
	is_locked bool NULL DEFAULT false,
	lock_reason text NULL,
	deactivate_reason text NULL,
	vat_registration_no varchar NULL,
	payment_terms int4 NULL,
	is_update_tracker bool NULL DEFAULT true,
	update_tracker_id int8 NULL,
	is_template bool NULL,
	threshold numeric NULL,
	CONSTRAINT tenant_account_account_number UNIQUE (tenant_id, account_number),
	CONSTRAINT tenant_account_pkey PRIMARY KEY (id)
);

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_trigger
        WHERE tgname = 'trg_check_tenant_account_insert'
    ) THEN
        CREATE TRIGGER trg_check_tenant_account_insert
        AFTER INSERT
        ON billing.tenant_account
        FOR EACH ROW
        EXECUTE FUNCTION billing_history.insert_tenant_account_history();
    END IF;
END;
$$;
 
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_trigger
        WHERE tgname = 'trg_tenant_account_delete'
    ) THEN
        CREATE TRIGGER trg_tenant_account_delete
        AFTER DELETE
        ON billing.tenant_account
        FOR EACH ROW
        EXECUTE FUNCTION billing_history.insert_tenant_account_history();
    END IF;
END;
$$;
 
   
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_trigger
        WHERE tgname = 'trg_tenant_account_update'
    ) THEN
        CREATE TRIGGER trg_tenant_account_update
        AFTER UPDATE
        ON billing.tenant_account
        FOR EACH ROW
        EXECUTE FUNCTION billing_history.insert_tenant_account_history();
    END IF;
END;
$$;

 
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'tenant_account_account_status_id_fkey'
    ) THEN
        ALTER TABLE billing.tenant_account
        ADD CONSTRAINT tenant_account_account_status_id_fkey
        FOREIGN KEY (account_status_id) REFERENCES billing.account_status(id);
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'tenant_account_account_type_id_fkey'
    ) THEN
        ALTER TABLE billing.tenant_account
        ADD CONSTRAINT tenant_account_account_type_id_fkey
        FOREIGN KEY (account_type_id) REFERENCES billing.account_type(id);
    END IF;
  
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'tenant_account_tenant_id_fkey'
    ) THEN
        ALTER TABLE billing.tenant_account
        ADD CONSTRAINT tenant_account_tenant_id_fkey
        FOREIGN KEY (tenant_id) REFERENCES configuration.tenant(id);
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'tenant_account_currency_id_fkey'
    ) THEN
        ALTER TABLE billing.tenant_account
        ADD CONSTRAINT tenant_account_currency_id_fkey
        FOREIGN KEY (currency_id) REFERENCES configuration.currency(id);
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_tenant_account_last_update_by'
    ) THEN
        ALTER TABLE billing.tenant_account
        ADD CONSTRAINT fk_tenant_account_last_update_by
        FOREIGN KEY (last_update_by) REFERENCES member.login(id);
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_tenant_account_login_id'
    ) THEN
        ALTER TABLE billing.tenant_account
        ADD CONSTRAINT fk_tenant_account_login_id
        FOREIGN KEY (created_by) REFERENCES member.login(id);
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_tenant_account_parent_id'
    ) THEN
        ALTER TABLE billing.tenant_account
        ADD CONSTRAINT fk_tenant_account_parent_id
        FOREIGN KEY (parent_id)
        REFERENCES billing.tenant_account(id)
        ON DELETE CASCADE ON UPDATE CASCADE;
    END IF;
END;
$$;
 

CREATE table if not exists billing_history.tenant_account_history (
	id int8 NOT NULL GENERATED ALWAYS AS IDENTITY( INCREMENT BY 1 MINVALUE 1 MAXVALUE 9223372036854775807 START 1 CACHE 1 NO CYCLE),
	tenant_account_id int8 NOT NULL,
	tenant_id int8 NOT NULL,
	currency_id int8 NOT NULL,
	account_status_id int8 NOT NULL,
	account_type_id int8 NOT NULL, 
	is_primary bool NOT NULL,
	account_number varchar NOT NULL,
	last_recharge numeric NOT NULL,
	current_balance numeric NOT NULL,
	previous_balance numeric NOT NULL,
	locked_balance numeric NOT NULL,
	previous_locked_balance numeric NOT NULL DEFAULT 0,
	description text NOT NULL,
	balance_limit numeric NOT NULL,
	record_guid uuid NOT NULL,
	is_active bool NOT NULL,
	is_deleted bool NOT NULL,
	created_date timestamp NOT NULL,
	created_by int8 NOT NULL,
	tag varchar NULL,
	parent_id int8 NULL,
	last_update_date timestamp NULL,
	last_update_by int8 NULL, 
	is_locked bool NULL DEFAULT false,
	lock_reason text NULL,
	deactivate_reason text NULL,
	vat_registration_no varchar NULL,
	payment_terms int4 NULL,
	is_update_tracker bool NULL DEFAULT true,
	update_tracker_id int8 NULL,
	is_template bool NULL,
	threshold numeric NULL,
	CONSTRAINT tenant_account_history_pkey PRIMARY KEY (id)
);
 

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'history_tenant_account_account_status_id_fkey'
    ) THEN
        ALTER TABLE billing_history.tenant_account_history
        ADD CONSTRAINT history_tenant_account_account_status_id_fkey
        FOREIGN KEY (account_status_id) REFERENCES billing.account_status(id);
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'history_tenant_account_account_type_id_fkey'
    ) THEN
        ALTER TABLE billing_history.tenant_account_history
        ADD CONSTRAINT history_tenant_account_account_type_id_fkey
        FOREIGN KEY (account_type_id) REFERENCES billing.account_type(id);
    END IF; 
	
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'history_tenant_account_client_id_fkey'
    ) THEN
        ALTER TABLE billing_history.tenant_account_history
        ADD CONSTRAINT history_tenant_account_client_id_fkey
        FOREIGN KEY (tenant_id) REFERENCES configuration.tenant(id);
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'history_tenant_account_currency_id_fkey'
    ) THEN
        ALTER TABLE billing_history.tenant_account_history
        ADD CONSTRAINT history_tenant_account_currency_id_fkey
        FOREIGN KEY (currency_id) REFERENCES configuration.currency(id);
    END IF;
END;
$$; 
  
--------- ACCOUNT CATEGORIES ------------------------------ ACCOUNT CATEGORIES ------------------------------------- ACCOUNT CATEGORIES -----------

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'ASSET',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false) 
where not exists (select 1 from billing.account_category where tag	='ASSET');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'LIABILITY',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false) 
where not exists (select 1 from billing.account_category where tag	='LIABILITY');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'INCOME',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false) 
where not exists (select 1 from billing.account_category where tag	='INCOME');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'EXPENSE',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false) 
where not exists (select 1 from billing.account_category where tag	='EXPENSE');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'CONTROL',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false) 
where not exists (select 1 from billing.account_category where tag	='CONTROL');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'EQUITY',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false) 
where not exists (select 1 from billing.account_category where tag	='EQUITY');

--------- ACCOUNT TYPES ------------------------------ ACCOUNT TYPES ------------------------------------- ACCOUNT TYPES --------------------------
----------------------------------------------------------------------------------SYSTEM-----------------------------------------------------------
ALTER TABLE billing.account_type
ADD COLUMN if not exists is_system boolean DEFAULT false; 
   
ALTER TABLE billing.account_type
ADD COLUMN IF NOT EXISTS account_category_id BIGINT NULL;
 
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.table_constraints tc
        WHERE tc.constraint_type = 'FOREIGN KEY'
          AND tc.table_schema = 'billing'
          AND tc.table_name = 'account_type'
          AND tc.constraint_name = 'fk_account_category'
    ) THEN
        ALTER TABLE billing.account_type
        ADD CONSTRAINT fk_account_category
        FOREIGN KEY (account_category_id)
        REFERENCES billing.account_category(id);
    END IF;
END
$$; 
  
INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'CASH',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'CASH');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'FEE_INCOME',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'INCOME')
where not exists (select 1 from billing.account_type where tag = 'FEE_INCOME');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'INTEREST_INCOME',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'INCOME')
where not exists (select 1 from billing.account_type where tag = 'INTEREST_INCOME');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'PENALTY_INCOME',NULL,NULL,NULL,false,(select id from billing.account_category where tag = 'INCOME')
where not exists (select 1 from billing.account_type where tag = 'PENALTY_INCOME');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'WRITE_OFF_EXPENSE',NULL,NULL,NULL,false,(select id from billing.account_category where tag = 'EXPENSE')
where not exists (select 1 from billing.account_type where tag = 'WRITE_OFF_EXPENSE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'SUSPENSE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'CONTROL')
where not exists (select 1 from billing.account_type where tag = 'SUSPENSE');

----------------------------------------------------------------------------------CLIENT-----------------------------------------------------------

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'PRINCIPAL_RECEIVABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET') 
where not exists (select 1 from billing.account_type where tag = 'PRINCIPAL_RECEIVABLE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'LOANS_RECEIVABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'LOANS_RECEIVABLE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'FEES_RECEIVABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'FEES_RECEIVABLE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'PENALTIES_RECEIVABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET') 
where not exists (select 1 from billing.account_type where tag = 'PENALTIES_RECEIVABLE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'INTEREST_RECEIVABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET') 
where not exists (select 1 from billing.account_type where tag = 'INTEREST_RECEIVABLE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'OVERPAYMENT_SURPLUS',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET') 
where not exists (select 1 from billing.account_type where tag = 'OVERPAYMENT_SURPLUS');


----------------------------------------------------------------------------------MTN-Cameroon Tenant-----------------------------------------------------------
--INSERT INTO "configuration".tenant (created_by,tenant_key,record_guid,is_active,is_deleted,created_date,tag,parent_id,last_update_date,last_update_by,allowed_clusters,is_pulsar)
--select 1,'MTN-Cameroon',uuid_generate_v4(),true,false,now(),NULL,NULL,NULL,NULL,'standalone',true 
--where not exists (select 1 from "configuration".tenant where tenant_key = 'MTN-Cameroon');
----------------------------------------------------------------------------------Item Type LOAN-----------------------------------------------------------
INSERT INTO "catalog".item_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id)
select uuid_generate_v4(),true,false,now(),1,'LOAN',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false)
where not exists (select 1 from "catalog".item_type where tag = 'LOAN' and tenant_id = (select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false));
----------------------------------------------------------------------------------Item Category-----------------------------------------------------------
INSERT INTO "catalog".item_category (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,allow_multiple_subscription,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'GENERAL',NULL,NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false)
where not exists (select 1 from "catalog".item_category where tag = 'GENERAL' and tenant_id = (select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false));
----------------------------------------------------------------------------------Fee Types-----------------------------------------------------------
INSERT INTO billing.fee_type(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'ONE_TIME',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false)
where not exists (select 1 from billing.fee_type where tag ='ONE_TIME' and tenant_id = (select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false));

INSERT INTO billing.fee_type_detail (fee_type_id,language_id,"name",description,created_date,created_by) 
select (select id from billing.fee_type where tag = 'ONE_TIME' and tenant_id = (select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false)),
1,'Loan One Time Fee','Loan One Time Fee',now(),1
where not exists (select 1 from billing.fee_type_detail where name = 'Loan One Time Fee' and description = 'Loan One Time Fee');

INSERT INTO billing.fee_type(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'PENALTY',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false)
where not exists (select 1 from billing.fee_type where tag ='PENALTY' and tenant_id = (select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false));

INSERT INTO billing.fee_type_detail (fee_type_id,language_id,"name",description,created_date,created_by) 
select (select id from billing.fee_type where tag = 'PENALTY' and tenant_id = (select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false)),
1,'Loan Penalty','Loan Penalty',now(),1
where not exists (select 1 from billing.fee_type_detail where name = 'Loan Penalty' and description = 'Loan Penalty');

ALTER TABLE billing.fee ADD column if not exists item_id BIGINT;
DO $$
BEGIN  
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.table_constraints tc
        JOIN information_schema.key_column_usage kcu
          ON tc.constraint_name = kcu.constraint_name
         AND tc.table_schema = kcu.table_schema
        WHERE tc.constraint_type = 'FOREIGN KEY'
          AND tc.table_schema = 'billing'
          AND tc.table_name = 'fee'
          AND kcu.column_name = 'item_id'
    ) THEN
        ALTER TABLE billing.fee
        ADD CONSTRAINT fee_item_id_fkey
        FOREIGN KEY (item_id)
        REFERENCES catalog.item(id);
    END IF;
END $$;


INSERT INTO "configuration".criteria 
(id,criteria_category_id, "name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 2115003001,
(select id from "configuration".criteria_category cc  where tag = 'FEE_PRICING_MODEL_TYPE'), 'Fixed Price',true,false,false,(select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false),uuid_generate_v4(),1,now(),'FIXED_PRICE',NULL,null,null,true,null,null
where not exists (select 1 from "configuration".criteria where tag ='FIXED_PRICE' and tenant_id = (select id from "configuration".tenant where tenant_key = 'business-wallet' and is_active=true and is_deleted=false));
 
	
	