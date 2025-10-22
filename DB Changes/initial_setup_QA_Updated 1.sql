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
 

-- DO $$
-- BEGIN
    -- IF NOT EXISTS (
        -- SELECT 1 FROM pg_constraint WHERE conname = 'history_tenant_account_account_status_id_fkey'
    -- ) THEN
        -- ALTER TABLE billing_history.tenant_account_history
        -- ADD CONSTRAINT history_tenant_account_account_status_id_fkey
        -- FOREIGN KEY (account_status_id) REFERENCES billing.account_status(id);
    -- END IF;

    -- IF NOT EXISTS (
        -- SELECT 1 FROM pg_constraint WHERE conname = 'history_tenant_account_account_type_id_fkey'
    -- ) THEN
        -- ALTER TABLE billing_history.tenant_account_history
        -- ADD CONSTRAINT history_tenant_account_account_type_id_fkey
        -- FOREIGN KEY (account_type_id) REFERENCES billing.account_type(id);
    -- END IF; 
	
    -- IF NOT EXISTS (
        -- SELECT 1 FROM pg_constraint WHERE conname = 'history_tenant_account_client_id_fkey'
    -- ) THEN
        -- ALTER TABLE billing_history.tenant_account_history
        -- ADD CONSTRAINT history_tenant_account_client_id_fkey
        -- FOREIGN KEY (tenant_id) REFERENCES configuration.tenant(id);
    -- END IF;

    -- IF NOT EXISTS (
        -- SELECT 1 FROM pg_constraint WHERE conname = 'history_tenant_account_currency_id_fkey'
    -- ) THEN
        -- ALTER TABLE billing_history.tenant_account_history
        -- ADD CONSTRAINT history_tenant_account_currency_id_fkey
        -- FOREIGN KEY (currency_id) REFERENCES configuration.currency(id);
    -- END IF;
-- END;
-- $$; 
  
--------- ACCOUNT CATEGORIES ------------------------------ ACCOUNT CATEGORIES ------------------------------------- ACCOUNT CATEGORIES -----------
INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'ASSET',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='ASSET');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'LIABILITY',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='LIABILITY');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'INCOME',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='INCOME');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'REVENUE',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='REVENUE');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'EXPENSE',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='EXPENSE');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'CONTROL',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='CONTROL');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'EQUITY',NULL,NULL,NULL,null 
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
select uuid_generate_v4(),true,false,now(),2,'CASH',NULL,NULL,NULL,true,(select id from billing.account_category where tag	= 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'CASH');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'LOAN_RECEIVABLE',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'LOAN_RECEIVABLE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'INTEREST_RECEIVABLE',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'INTEREST_RECEIVABLE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'FEE_RECEIVABLE',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'FEE_RECEIVABLE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'PENALTY_RECEIVABLE',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'PENALTY_RECEIVABLE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'INTEREST_INCOME',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'REVENUE')
where not exists (select 1 from billing.account_type where tag = 'INTEREST_INCOME');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'FEE_INCOME',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'REVENUE')
where not exists (select 1 from billing.account_type where tag = 'FEE_INCOME');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'PENALTY_INCOME',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'REVENUE')
where not exists (select 1 from billing.account_type where tag = 'PENALTY_INCOME');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'INTEREST_COLLECTED',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'REVENUE')
where not exists (select 1 from billing.account_type where tag = 'INTEREST_COLLECTED');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'FEE_COLLECTED',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'REVENUE')
where not exists (select 1 from billing.account_type where tag = 'FEE_COLLECTED');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'PENALTY_COLLECTED',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'REVENUE')
where not exists (select 1 from billing.account_type where tag = 'PENALTY_COLLECTED');


-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'LOANS_DISBURSED',NULL,NULL,NULL,true,(select id from billing.account_category where tag	= 'ASSET')
-- where not exists (select 1 from billing.account_type where tag = 'LOANS_DISBURSED');
 
-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'FEE_INCOME',NULL,NULL,NULL,true,(select id from billing.account_category where tag	= 'INCOME')
-- where not exists (select 1 from billing.account_type where tag = 'FEE_INCOME');

-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'INTEREST_INCOME',NULL,NULL,NULL,true,(select id from billing.account_category where tag	= 'INCOME')
-- where not exists (select 1 from billing.account_type where tag = 'INTEREST_INCOME');

-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'PENALTY_INCOME',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'INCOME')
-- where not exists (select 1 from billing.account_type where tag = 'PENALTY_INCOME');

-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'WRITE_OFF_EXPENSE',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'EXPENSE')
-- where not exists (select 1 from billing.account_type where tag = 'WRITE_OFF_EXPENSE');

-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'SUSPENSE',NULL,NULL,NULL,true,(select id from billing.account_category where tag	= 'CONTROL')
-- where not exists (select 1 from billing.account_type where tag = 'SUSPENSE');
 
----------------------------------------------------------------------------------CLIENT-----------------------------------------------------------
insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'WALLET_CASH',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'WALLET_CASH');

insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'EXTERNAL_SOURCE_PAYMENT',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'EQUITY')
where not exists (select 1 from billing.account_type where tag = 'EXTERNAL_SOURCE_PAYMENT');

insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'OVERPAYMENT_SURPLUS',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET') 
where not exists (select 1 from billing.account_type where tag = 'OVERPAYMENT_SURPLUS');

insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'LOAN_PAYABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'LIABILITY') 
where not exists (select 1 from billing.account_type where tag = 'LOAN_PAYABLE');

insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'INTEREST_PAYABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'LIABILITY') 
where not exists (select 1 from billing.account_type where tag = 'INTEREST_PAYABLE');

insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'FEE_PAYABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'LIABILITY') 
where not exists (select 1 from billing.account_type where tag = 'FEE_PAYABLE');

insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'PENALTY_PAYABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'LIABILITY') 
where not exists (select 1 from billing.account_type where tag = 'PENALTY_PAYABLE');

insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'INTEREST_EXPENSE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'EXPENSE') 
where not exists (select 1 from billing.account_type where tag = 'INTEREST_EXPENSE');

insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'FEE_EXPENSE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'EXPENSE') 
where not exists (select 1 from billing.account_type where tag = 'FEE_EXPENSE');

insert into billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),2,'PENALTY_EXPENSE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'EXPENSE') 
where not exists (select 1 from billing.account_type where tag = 'PENALTY_EXPENSE');


-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'PRINCIPAL_RECEIVABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'LIABILITY') 
-- where not exists (select 1 from billing.account_type where tag = 'PRINCIPAL_RECEIVABLE');

-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'WALLET_CASH',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET')
-- where not exists (select 1 from billing.account_type where tag = 'WALLET_CASH');

-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'FEES_RECEIVABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'LIABILITY')
-- where not exists (select 1 from billing.account_type where tag = 'FEES_RECEIVABLE');

-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'PENALTIES_RECEIVABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'LIABILITY') 
-- where not exists (select 1 from billing.account_type where tag = 'PENALTIES_RECEIVABLE');

-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'INTEREST_RECEIVABLE',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'LIABILITY') 
-- where not exists (select 1 from billing.account_type where tag = 'INTEREST_RECEIVABLE');

-- INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
-- select uuid_generate_v4(),true,false,now(),2,'OVERPAYMENT_SURPLUS',NULL,NULL,NULL,false,(select id from billing.account_category where tag	= 'ASSET') 
-- where not exists (select 1 from billing.account_type where tag = 'OVERPAYMENT_SURPLUS');
 

----------------------------------------------------------------------------------Item Type LOAN-----------------------------------------------------------
INSERT INTO "catalog".item_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id)
select uuid_generate_v4(),true,false,now(),2,'LOAN',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)
where not exists (select 1 from "catalog".item_type where tag = 'LOAN' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
----------------------------------------------------------------------------------Item Category-----------------------------------------------------------
INSERT INTO "catalog".item_category (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,allow_multiple_subscription,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'GENERAL',NULL,NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)
where not exists (select 1 from "catalog".item_category where tag = 'GENERAL' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
----------------------------------------------------------------------------------Fee Types-----------------------------------------------------------
INSERT INTO billing.fee_type(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'ONE_TIME',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)
where not exists (select 1 from billing.fee_type where tag ='ONE_TIME' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));

INSERT INTO "configuration"."language" 
("name",code,created_by,is_active,is_deleted,language_ml,used_for_translation,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,is_rtl) 
select 
'English','en',2,true,false,NULL,true,uuid_generate_v4(),now(),'ENGLISH',NULL,null,null,true
where not exists (select 1 from "configuration"."language" where name = 'English');
 
 
INSERT INTO billing.fee_type_detail (fee_type_id,language_id,"name",description,created_date,created_by) 
select (select id from billing.fee_type where tag = 'ONE_TIME' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)),
(select id from "configuration"."language" where name = 'English'),'Loan One Time Fee','Loan One Time Fee',now(),2
where not exists (select 1 from billing.fee_type_detail where name = 'Loan One Time Fee' and description = 'Loan One Time Fee');

INSERT INTO billing.fee_type(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),2,'PENALTY',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)
where not exists (select 1 from billing.fee_type where tag ='PENALTY' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));

INSERT INTO billing.fee_type_detail (fee_type_id,language_id,"name",description,created_date,created_by) 
select (select id from billing.fee_type where tag = 'PENALTY' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)),
(select id from "configuration"."language" where name = 'English'),'Loan Penalty','Loan Penalty',now(),2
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
 
INSERT INTO "configuration".criteria_type (id, "name",description,created_by,is_active,is_deleted,tag,record_guid,created_date,parent_id,last_update_date,last_update_by,is_editable) 
select 1,'login',NULL,2,true,false,'LOGIN',uuid_generate_v4(),now(),NULL,NULL,NULL,true
where not exists (select 1 from "configuration".criteria_type where id=1);

INSERT INTO "configuration".criteria_type (id, "name",description,created_by,is_active,is_deleted,tag,record_guid,created_date,parent_id,last_update_date,last_update_by,is_editable) 
select 2,'user',NULL,2,true,false,'USER',uuid_generate_v4(),now(),NULL,NULL,NULL,true
where not exists (select 1 from "configuration".criteria_type where id=2);

INSERT INTO "configuration".criteria_type (id, "name",description,created_by,is_active,is_deleted,tag,record_guid,created_date,parent_id,last_update_date,last_update_by,is_editable) 
select 3,'transaction',NULL,2,true,false,'TRANSACTION',uuid_generate_v4(),now(),NULL,NULL,NULL,true
where not exists (select 1 from "configuration".criteria_type where id=3);

INSERT INTO "configuration".criteria_type (id, "name",description,created_by,is_active,is_deleted,tag,record_guid,created_date,parent_id,last_update_date,last_update_by,is_editable) 
select 4,'operation access rules',NULL,2,true,false,'OPERATION_ACCESS_RULES',uuid_generate_v4(),now(),NULL,NULL,NULL,false
where not exists (select 1 from "configuration".criteria_type where id=4);

 
INSERT INTO "configuration".criteria_category (id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description)
select 101,'transaction payment service',2,(select id from "configuration".criteria_type where tag ='TRANSACTION'),true,false,false,uuid_generate_v4(),now(),'TRANSACTION_PAYMENT_SERVICE',NULL,NULL,NULL,NULL,null
where not exists (select 1 from  "configuration".criteria_category where id= 101);

INSERT INTO "configuration".criteria_category (id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description)
select 201,'User type',2,(select id from "configuration".criteria_type where tag ='USER'),true,false,false,uuid_generate_v4(),now(),'USER_TYPE',NULL,NULL,NULL,NULL,NULL
where not exists (select 1 from  "configuration".criteria_category where id= 201);

INSERT INTO "configuration".criteria_category (id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description)
select 12301,'login type',2,(select id from "configuration".criteria_type where tag ='LOGIN'),true,false,false,uuid_generate_v4(),now(),'LOGIN_TYPE',NULL,NULL,NULL,NULL,NULL
where not exists (select 1 from  "configuration".criteria_category where id= 12301);

INSERT INTO "configuration".criteria_category (id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description)
select 401,'Fee Pricing Model Type',2,(select id from "configuration".criteria_type where tag ='OPERATION_ACCESS_RULES'),true,false,false,uuid_generate_v4(),now(),'FEE_PRICING_MODEL_TYPE',NULL,NULL,NULL,NULL,NULL
where not exists (select 1 from  "configuration".criteria_category where id= 401);
 

CREATE OR REPLACE FUNCTION update_tracker.usp_insert_update_tracker()
 RETURNS trigger
 LANGUAGE plpgsql
AS $function$
BEGIN
    -- Function intentionally left blank to disable its effect.
    RETURN NEW;
END
$function$;
 
insert into "configuration".criteria 
(id,criteria_category_id, "name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 03401001,
(select id from "configuration".criteria_category cc  where tag = 'FEE_PRICING_MODEL_TYPE'), 'Fixed Price',true,false,false,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false),uuid_generate_v4(),2,now(),'FIXED_PRICE',NULL,null,null,true,null,null
where not exists (select 1 from "configuration".criteria where tag ='FIXED_PRICE' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
 
insert into "configuration".criteria 
(id,criteria_category_id, "name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 03201001,
(select id from "configuration".criteria_category cc  where tag = 'USER_TYPE'), 'Agent',true,false,false,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false),uuid_generate_v4(),2,now(),'AGENT',NULL,null,null,true,null,null
where not exists (select 1 from "configuration".criteria where tag ='AGENT' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
   
insert into "configuration".criteria 
(id,criteria_category_id, "name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 03101001,
(select id from "configuration".criteria_category cc  where tag = 'TRANSACTION_PAYMENT_SERVICE'), 'Online',true,false,false,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false),uuid_generate_v4(),2,now(),'ONLINE',NULL,null,null,true,null,null
where not exists (select 1 from "configuration".criteria where tag ='ONLINE' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
  
insert into "configuration".criteria 
(id,criteria_category_id, "name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 03301001,
(select id from "configuration".criteria_category cc  where tag = 'LOGIN_TYPE'), 'Client',true,false,false,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false),uuid_generate_v4(),2,now(),'CLIENT',NULL,null,null,true,null,null
where not exists (select 1 from "configuration".criteria where tag ='CLIENT' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
    
----------------------------------------------------------------------------------MTN-Cameroon Tenant-----------------------------------------------------------
insert into "configuration".tenant 
(created_by,tenant_key,record_guid,is_active,is_deleted,created_date,tag,parent_id,last_update_date,last_update_by,allowed_clusters,is_pulsar) 
select null,'mtn_cameroon',uuid_generate_v4(),true,false,now(),null,null,null,null,'standalone',false
where not exists (select 1 from "configuration".tenant where tenant_key = 'mtn_cameroon');
  

INSERT INTO "member".login (record_guid,client_id,user_id,provider_id,external_id,created_date,tenant_id,username,type_id,is_deleted,mobile_number,is_mobile_number_verified,
can_login_with_mobile_number,status_id,social_media_provider,kyc,two_factor_enabled,secret_key,two_factor_method,two_factor_setup_completed,mobile_change_attempts,mobile_otp_send_attempts,last_mobile_change,last_mobile_otp_send,last_otp_send,is_update_tracker,update_tracker_id,client_public_key,private_key,public_key,salt,activation_email_last_sent)
select 'a9fdf25f-d6b1-3d43-8121-5a95bbf6fccb',NULL,null,NULL,
null,now(),3,'admin',
null,
false,'',true,true,
null,
NULL,NULL,true,NULL,NULL,NULL,0,0,NULL,NULL,NULL,true,null,NULL,NULL,NULL,NULL,null
where not exists (select 1 from "member".login  where record_guid  = 'a9fdf25f-d6b1-3d43-8121-5a95bbf6fccb');
 


INSERT INTO configuration.global_configuration ("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,is_template,service_id)
select  'Identity_Service', '{  "Authority": "https://keycloak-rke-qa.montylocal.net/realms/mtn_cameroon",  "BaseUrl": "https://keycloak-rke-qa.montylocal.net",  "Clients": [   {      "ClientId": "backend-services",      "ClientGuid": "4e403a2c-84bb-45df-ba7c-9d877e9d05a4",      "DefaultRoles": [        "offline_access",        "uma_authorization",        "default-roles-mtn_cameroon"      ],            "ClientSecret": "pJFz8the8hiaTzJSz3r2X9sAEkH8kT3u"   }  ],  "TokenEndpoint": "https://keycloak-rke-qa.montylocal.net/realms/mtn_cameroon/protocol/openid-connect/token",  "Realm": "mtn_cameroon",  "Enabled": true,  "keys":[{"kid":"XLCaprE_6lTFXdkYXkXgPfqk45Nx-BYLzq9pbJwmniM","kty":"RSA","alg":"RS256","use":"sig","n":"57FzD5syisY0CU4yX41GrO50082apj5RGYUu0abXaDKQAzHudKBZOpxMlzTybwSTqiNdk1FDowTK_7cxxhhCjh8n9HZe4uvcPkMTRdEYeZ4ygPEqCxfg4ga-1HujA9ULdeyPBC0Q5DcJhx_PDDTgDVmQXPYDnotBKooYkAGQD_1SDAs4Iymu0mUrQi8ldDZ5La9VwZxpRQUjz0pKPzJgblDywToiLrlG5Wo0XF8vSpT9A9cMMdjcwRI_TfDAn3_gFH8TcCExYWs-sHvhlXJ7kyoD3ctYiLoSY0gyhcxYmareznDRE6Nx378FJA7BlKeQXsT1o5cwEh2x2UXue5Qnqw","e":"AQAB","x5c":["MIICpzCCAY8CBgGWpeMVWTANBgkqhkiG9w0BAQsFADAXMRUwEwYDVQQDDAxNVE5fQ0FNRVJPT04wHhcNMjUwNTA2MTM1NTQ0WhcNMzUwNTA2MTM1NzI0WjAXMRUwEwYDVQQDDAxNVE5fQ0FNRVJPT04wggEiMA0GCSqGSIb3DQEBAQUAA4IBDwAwggEKAoIBAQDnsXMPmzKKxjQJTjJfjUas7nTTzZqmPlEZhS7RptdoMpADMe50oFk6nEyXNPJvBJOqI12TUUOjBMr/tzHGGEKOHyf0dl7i69w+QxNF0Rh5njKA8SoLF+DiBr7Ue6MD1Qt17I8ELRDkNwmHH88MNOANWZBc9gOei0EqihiQAZAP/VIMCzgjKa7SZStCLyV0Nnktr1XBnGlFBSPPSko/MmBuUPLBOiIuuUblajRcXy9KlP0D1wwx2NzBEj9N8MCff+AUfxNwITFhaz6we+GVcnuTKgPdy1iIuhJjSDKFzFiZqt7OcNETo3HfvwUkDsGUp5BexPWjlzASHbHZRe57lCerAgMBAAEwDQYJKoZIhvcNAQELBQADggEBAKjlIM0ZXwRxy8hBH/moXDcuVxqnUKBGHrh88jDicWrt/JBvbB3aER2ZVJVHko33fA3Kq3aXLi5FHMJI9pjyGIszxt6Q0wiHYuAQ66vXcZnJxzjzhmJz13qT0gbUsxOK48Fp6T/uTUE5o8kLzjboqBmjw3to9sm+MiH0Yei0vKm7ORCvreYk+jYqHYSU9qfOdrmHZeiu8ejBwKPR2yY73GHLWTTWVIiCVb5ofLAg6uy2J6KpiPI3HMNoUM3ps2dOVKZiWafRNNUnNFo434vpl7TGK1KmHWmX3muF/jkQHfDDT6t44Mc62kAwjDWBCmQ91a5esCDetvV2eMRGkUHcqas="],"x5t":"Zo7xlyWSzf1hfswvtyo52Mt8bRA","x5t#S256":"J2cmWhhwDLD2mbGK2JGj-etpd1ZRgVQXQLfUc_MHGsE"},{"kid":"2IUFOfg5DbfV8gmpUi7rfll1WSxusVvkwiCvDbE_FCQ","kty":"RSA","alg":"RSA-OAEP","use":"enc","n":"rj_6MQwYPcjrpNase-ZmUnKZpi7Kr-mcjXmGiUqOkJgfFx7YkWc1iDioqVYLzzfkt_LTN5G-MIH5AJUkOV7w5N2xcFRcFeL3lTcjUR1LSnxjmD6hMwu2GxJheow5aWKiW_Q2hVC-IKrVBLkecOQ9Sx9lFaIXJWRYcx7kWyMueklmlXZPofLFI1z14HPw2HrzD3gw0w0gvC_qe5dOpOiu5_om_MaSsaSWipuNobK-Vba-bKvedUJYSLSmnNeOXP1l7D4BmZ8BME2Z-d1pFfsa1KcTFER1qExbLySJ2qJ2pYy-c7Lvvq8RswFO9KZ1JCvKkhw2bvup1_ydLDOOFR256w","e":"AQAB","x5c":["MIICpzCCAY8CBgGWpeMWWDANBgkqhkiG9w0BAQsFADAXMRUwEwYDVQQDDAxNVE5fQ0FNRVJPT04wHhcNMjUwNTA2MTM1NTQ1WhcNMzUwNTA2MTM1NzI1WjAXMRUwEwYDVQQDDAxNVE5fQ0FNRVJPT04wggEiMA0GCSqGSIb3DQEBAQUAA4IBDwAwggEKAoIBAQCuP/oxDBg9yOuk1qx75mZScpmmLsqv6ZyNeYaJSo6QmB8XHtiRZzWIOKipVgvPN+S38tM3kb4wgfkAlSQ5XvDk3bFwVFwV4veVNyNRHUtKfGOYPqEzC7YbEmF6jDlpYqJb9DaFUL4gqtUEuR5w5D1LH2UVohclZFhzHuRbIy56SWaVdk+h8sUjXPXgc/DYevMPeDDTDSC8L+p7l06k6K7n+ib8xpKxpJaKm42hsr5Vtr5sq951QlhItKac145c/WXsPgGZnwEwTZn53WkV+xrUpxMURHWoTFsvJInaonaljL5zsu++rxGzAU70pnUkK8qSHDZu+6nX/J0sM44VHbnrAgMBAAEwDQYJKoZIhvcNAQELBQADggEBABPfjc+e+D1b5DXOvaI1S/XWfa+H0mA1AnKbr0B+Res5M712qaEoq8kQk+Cg44nfW2811GS5auUDZzYSRQVPbUFXJNr+KX1KvytvD98WDZ8/eXlzwiOnvo+JxITVflOX7hSbdFGJ25SXv7URQjPne+/3V43sid0XPviuq5X/IrB0yIsInhhlDXaZuVt61n+F4R+0Zea/MFl3N+xP86FO24GodXmceqiP5ul2DIVjSu9/nMThDIGAmsCFaI2XXFiBAb8jNxUFmSObcTacQVSnqzjb2AYqCaeqFej9yALlL50RUzunziYswzBwWD041nq8npKjX8Dh6DrG0F/3Oxwe2Og="],"x5t":"4hlZ0LuocfDJybpbVPPlBixkW1E","x5t#S256":"veZr-M7aX9b4RpAe2cN71IqLHnWJ0DuZLKXSU6HSqaE"}]}',
	true,false,NULL,NULL,NULL,false,NULL,NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon'),
	uuid_generate_v4(),2,now(),NULL,NULL,NULL,NULL,NULL,NULL,false,null 
	where not exists (select 1 from "configuration".global_configuration gc where key = 'Identity_Service' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon'));

INSERT INTO "member"."user" (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id,client_id,provider_id,user_type_id,profile_url,profile_id,user_category_id,activation_email_last_sent)
select 'c015595b-ef57-4cb4-bb03-834d9114d45a',true,false,now(),2,NULL,NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon'),NULL,NULL,
(select id from "configuration".criteria c where tag = 'AGENT' and tenant_id =(select id from "configuration".tenant where tenant_key = 'mtn_cameroon')),NULL,NULL,NULL,NULL
where not exists (select 1 from "member"."user"  where record_guid = 'c015595b-ef57-4cb4-bb03-834d9114d45a');
 
INSERT INTO "member".login (record_guid,client_id,user_id,provider_id,external_id,created_date,tenant_id,username,type_id,is_deleted,mobile_number,is_mobile_number_verified,
can_login_with_mobile_number,status_id,social_media_provider,kyc,two_factor_enabled,secret_key,two_factor_method,two_factor_setup_completed,mobile_change_attempts,mobile_otp_send_attempts,last_mobile_change,last_mobile_otp_send,last_otp_send,is_update_tracker,update_tracker_id,client_public_key,private_key,public_key,salt,activation_email_last_sent)
select 'a9fdf25f-d6b1-3d43-8121-5a95bbf6fccb',NULL,(select id from "member".user where record_guid = 'c015595b-ef57-4cb4-bb03-834d9114d45a'),NULL,
'a9fff25f-d6b1-4d43-8021-5a95bff66ccb',now(),(select id from "configuration".tenant where tenant_key = 'mtn_cameroon'),'admin',
(select id from "configuration".criteria c where tag='CLIENT' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon')),false,'96170648246666',true,true,(select id from "configuration".criteria c where tag='ONLINE' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon')),
NULL,NULL,true,NULL,NULL,NULL,0,0,NULL,NULL,NULL,true,null,NULL,NULL,NULL,NULL,null
where not exists (select 1 from "member".login  where record_guid  = 'a9fdf25f-d6b1-3d43-8121-5a95bbf6fccb');
 
INSERT INTO "member".contact 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,provider_id,client_id,user_id,telephone_number,mobile_number,email,is_primary,contact_type_id,first_name,last_name,country_id,company_email,company_website,title_id,profession_id,gender_id,date_of_birth,profile_id,department_id,position_at_company,extension_code,nationality_id,company_name)
select 
'fdd3f1ae-bfa4-41ce-a72b-acbbc749d319',true,false,now(),2,NULL,NULL,null,null,NULL,NULL,(select id from "member"."user" where record_guid = 'c015595b-ef57-4cb4-bb03-834d9114d45a'),
'96171162091','96171162091','ismail.hajali@montymobile.com',true,NULL,'Ismail','Haj Ali',NULL,'ismail.hajali@montymobile.com','ismail.hajali@montymobile.com',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,null
where not exists (select 1 from "member".contact c where record_guid = 'fdd3f1ae-bfa4-41ce-a72b-acbbc749d319');

--------------------------------------------------------------- 08 - 05 - 2025
alter table billing.ledger_entry add column if not exists item_id bigint;
DO $$
begin
	 IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'ledger_entry_item_id_fkey'
    ) THEN
        ALTER TABLE billing.ledger_entry
        ADD CONSTRAINT ledger_entry_item_id_fkey
        FOREIGN KEY (item_id) REFERENCES catalog.item(id);
    END IF;
	
END;
$$;

INSERT INTO configuration.currency (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",symbol,country_id,currency_enum,code,is_default,decimal_places,"number") 
select 
uuid_generate_v4(),true,false,now(),2,'US_DOLLARS',NULL,null,null,'US Dollars','$',NULL,0,'USD',false,NULL,840
	where not exists (select 1 from "configuration".currency where tag = 'US_DOLLARS');
	

INSERT INTO billing.account_status (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by)
select uuid_generate_v4(),true,false,now(),2,'ACTIVE',NULL,NULL,null where not exists (select 1 from billing.account_status where tag = 'ACTIVE');



INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='CASH'),
true, 'ACC-KCCB5FDJ6HFF24', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', -10000000, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF24');

 
INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='LOAN_RECEIVABLE'),
true, 'ACC-KCCB5FDJ6HFF30', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF30');


update "configuration".tenant set created_by = 2 where tenant_key ='mtn_cameroon';


INSERT INTO configuration.system_configuration 
("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,service_id) 
select 
'Rate_Limit','{"Options":{"Enable":true,"Limit":100,"WindowSize":"00:00:10","InitialBlockTime":"00:00:30","BlockTimeMultiplier":1.1,"MaxBlocksPerDay":3},"Blacklist":["192.168.0.1","10.0.0.5","12.21.12.21"],"Whitelist":["127.0.0.1","12.12.12"]}',
true,false,0,0,0,false,'',0,0,'Rate_limit',uuid_generate_v4(),2,now(),'',NULL,NULL,NULL,NULL,NULL,null
where not exists (select 1 from configuration.system_configuration where key = 'Rate_Limit');
	
INSERT INTO configuration.system_configuration 
("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,service_id) 
select 
'Media_Service','{
  "EndPoint": "minio-api-rke-qa.montylocal.net",
  "AccessKey": "jUWzKEaTQKrWLgthb8rm",
  "SecretKey": "EVbgNV9Qs7nxy50TCNYze8P263hb7TjG1JSA7cjy",
  "BaseUrl": "https://mm-omni-api-software-qa.montylocal.net/media"
}',true,false,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,uuid_generate_v4(),2,now(),NULL,NULL,NULL,NULL,NULL,NULL,null
where not exists (select 1 from configuration.system_configuration where key = 'Media_Service');

INSERT INTO configuration.system_configuration 
("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,service_id) 
select 
'DB_ACCESS_KEY','GSoU5FBu1AKyBWZCv2f_Na3KFwnIgFWaE8ex5SDHdM1KKAPFetbuzaRxTeL4Eops.Sg_DTyawcs0oRF37fN6XDUGXEDaW.fQEj8NYyIAXmxXmFmSumxL1YCuL1bXKMmrAjnrMamL4fpjEVWdivAkSd',
true,false,NULL,NULL,NULL,false,NULL,NULL,NULL,NULL,uuid_generate_v4(),2,now(),NULL,NULL,NULL,NULL,NULL,NULL,null
where not exists (select 1 from configuration.system_configuration where key = 'DB_ACCESS_KEY');


alter table "member".user add column if not exists agent_id int4;
alter table "member".user add column if not exists subscription_correlation_id character varying;


update "member".login  set external_id = 'a9fff25f-d6b1-4d43-8021-5a95bff66ccb' where record_guid='a9fdf25f-d6b1-3d43-8121-5a95bbf6fccb';


alter table "member"."class" add column if not exists min_range numeric;
alter table "member"."class" add column if not exists max_range numeric;


INSERT INTO "member".client_category (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id,publish_topic_id,is_update_tracker,update_tracker_id)
select uuid_generate_v4(),true,false,now(),2,'DEFAULT',NULL,null,null,3,NULL,true,null
where not exists (select 1 from "member".client_category where tag = 'DEFAULT');


INSERT INTO "member".client 
(record_guid,identity_proof_id,title_id,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,client_type_id,last_sent_message_date,activation_email_last_sent,zone_id,is_primary,tenant_id,external_profile_id,
"name",billing_type_id,client_category_id,price_model_id,logo_url,account_profile_id,is_used_for_dlr,is_update_tracker,update_tracker_id,publish_topic_id,profile_id,"comment",class_id,parent_user_id,status_id)
select 
uuid_generate_v4(),NULL,NULL,true,false,now(),2,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,3,NULL,'Test client',NULL,(select id from member.client_category where tag = 'DEFAULT'),
NULL,NULL,NULL,NULL,true,null,NULL,null,NULL,NULL,NULL,NULL
where not exists (select 1 from "member".client  where name  = 'Test client');


INSERT INTO "configuration".global_configuration ("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,is_template,service_id)
select 'Billing_AccountNumber_Format','{ "Length": "18","Prefix": "ACC-","Suffix": "","UseNumbersOnly": "false" }',
	true,false,NULL,NULL,NULL,false,NULL,NULL,NULL,NULL,3,uuid_generate_v4(),2,now(),NULL,NULL,NULL,NULL,NULL,NULL,false,NULL
	where not exists (select 1 from "configuration".global_configuration where key = 'Billing_AccountNumber_Format' and tenant_id = 3);



insert into "configuration".tenant_currency (tenant_id, currency_id, is_default)
select (select id from "configuration".tenant where tenant_key ='mtn_cameroon'),(select id from "configuration".currency where tag ='US_DOLLARS'),false
where   not exists (select 1 from "configuration".tenant_currency where 
tenant_id = (select id from "configuration".tenant where tenant_key ='mtn_cameroon')
and currency_id = (select id from "configuration".currency where tag ='US_DOLLARS')
);


insert into "configuration".tenant_currency (tenant_id, currency_id, is_default)
select (select id from "configuration".tenant where tenant_key ='mtn_cameroon'),(select id from "configuration".currency where tag ='WEST_AFRICAN_CFA_FRANC'),false
where not exists (select 1 from "configuration".tenant_currency where 
tenant_id = (select id from "configuration".tenant where tenant_key ='mtn_cameroon')
and currency_id = (select id from "configuration".currency where tag ='WEST_AFRICAN_CFA_FRANC')
);


insert into "configuration".tenant_currency (tenant_id, currency_id, is_default)
select (select id from "configuration".tenant where tenant_key ='mtn_cameroon'),(select id from "configuration".currency where tag ='CENTRAL_AFRICAN_CFA_FRANC'),true
where not exists (select 1 from "configuration".tenant_currency where 
tenant_id = (select id from "configuration".tenant where tenant_key ='mtn_cameroon')
and currency_id = (select id from "configuration".currency where tag ='CENTRAL_AFRICAN_CFA_FRANC')
);

 
	
INSERT INTO "configuration".criteria_type ("name",description,created_by,is_active,is_deleted,tag,record_guid,created_date,parent_id,last_update_date,last_update_by,is_editable)
select 'transaction',NULL,2,true,false,'TRANSACTION',uuid_generate_v4(),now(),NULL,NULL,NULL,true 
where not exists (select 1 from "configuration".criteria_type where tag ='TRANSACTION');

INSERT INTO "configuration".criteria_category (id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description)
select  10601,'transaction status',2,(select id from "configuration".criteria_type where tag ='TRANSACTION'),true,false,false,uuid_generate_v4(),now(),'TRANSACTION_STATUS',NULL,null,null,NULL,NULL 
where not exists (select 1 from "configuration".criteria_category where tag = 'TRANSACTION_STATUS');


INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 
(select id from "configuration".criteria_category where tag = 'TRANSACTION_STATUS'),0310601001,'In Progress',true,false,true,3,uuid_generate_v4(),2,now(),'INPROGRESS',NULL,NULL,NULL,true,null,null
where not exists (select 1 from "configuration".criteria where tag = 'INPROGRESS' and tenant_id = (select id from configuration.tenant where tenant_key = 'mtn_cameroon'));


INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 
(select id from "configuration".criteria_category where tag = 'TRANSACTION_STATUS'),0310601002,'Failed',true,false,true,3,uuid_generate_v4(),2,now(),'FAILED',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where tag = 'FAILED' and tenant_id = (select id from configuration.tenant where tenant_key = 'mtn_cameroon'));
	

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 
(select id from "configuration".criteria_category where tag = 'TRANSACTION_STATUS'),0310601003,'Settled',true,false,false,3,uuid_generate_v4(),2,now(),'SETTLED',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where tag = 'SETTLED' and tenant_id = (select id from configuration.tenant where tenant_key = 'mtn_cameroon'));

 
INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 
(select id from "configuration".criteria_category where tag = 'TRANSACTION_STATUS'),0310601004,'Paid',true,false,true,3,uuid_generate_v4(),2,now(),'PAID',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where tag = 'PAID' and tenant_id = (select id from configuration.tenant where tenant_key = 'mtn_cameroon'));


INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 
(select id from "configuration".criteria_category where tag = 'TRANSACTION_STATUS'),0310601005,'Cancelled',true,false,true,3,uuid_generate_v4(),2,now(),'CANCELLED',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where tag = 'CANCELLED' and tenant_id = (select id from configuration.tenant where tenant_key = 'mtn_cameroon'));


INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 
(select id from "configuration".criteria_category where tag = 'TRANSACTION_STATUS'),0310601006,'Pending',true,false,true,3,uuid_generate_v4(),2,now(),'PENDING',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where tag = 'PENDING' and tenant_id = (select id from configuration.tenant where tenant_key = 'mtn_cameroon'));

	
	
alter table "catalog".item add column if not exists interest_percentage numeric;

 
INSERT INTO "configuration".criteria_category (id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description) 
select 
	 10602,'transaction type',2,(select id from "configuration".criteria_type where tag = 'TRANSACTION'),true,false,false,uuid_generate_v4(),now(),'TRANSACTION_TYPE',NULL,null,null,NULL,null
where not exists (select 1 from "configuration".criteria_category where tag = 'TRANSACTION_TYPE');

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 
(select id from "configuration".criteria_category where tag = 'TRANSACTION_TYPE'),0310602001,'Loan',true,false,true,(select id from configuration.tenant where tenant_key = 'mtn_cameroon'),uuid_generate_v4(),2,now(),'LOAN',NULL,NULL,NULL,true,null,null
where not exists (select 1 from "configuration".criteria where tag = 'LOAN' and tenant_id = (select id from configuration.tenant where tenant_key = 'mtn_cameroon'));


INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 
(select id from "configuration".criteria_category where tag = 'TRANSACTION_TYPE'),0310602002,'Loan Disbursed',true,false,true,(select id from configuration.tenant where tenant_key = 'mtn_cameroon'),uuid_generate_v4(),2,now(),'LOANDISBURSED',NULL,NULL,NULL,true,null,null
where not exists (select 1 from "configuration".criteria where tag = 'LOANDISBURSED' and tenant_id = (select id from configuration.tenant where tenant_key = 'mtn_cameroon'));
 
CREATE OR REPLACE FUNCTION billing.fn_v1_check_low_budget()
 RETURNS trigger
 LANGUAGE plpgsql
AS $function$
begin
	perform infrastructure.fn_v1_request_add(p_created_by => NEW.created_by,
										p_request_type_tag => 'IMMEDIATE',
										p_payload => json_build_object('TenantAccountId', NEW.id, 'TenantId', NEW.tenant_id)::jsonb,
										p_operation_tag => 'ACCOUNT_LOW_BUDGET',
										p_tenant_id => NEW.tenant_id,
										p_external_id => NEW.id::character varying,
										p_request_source_name => 'billing.check_low_budget',
										p_priority => 1,
										p_scheduled_date => CURRENT_TIMESTAMP AT TIME ZONE 'UTC'
										);
	
    RETURN NEW;
EXCEPTION
    WHEN OTHERS then 
      DECLARE
            sp_context text;
        BEGIN
            GET STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            CALL "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, null);
        RETURN NEW;
	   END;
END;
$function$
;



DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM pg_trigger t
        JOIN pg_class c ON t.tgrelid = c.oid
        JOIN pg_namespace n ON c.relnamespace = n.oid
        WHERE t.tgname = 'trg_check_low_budget'
        AND c.relname = 'tenant_account'
        AND n.nspname = 'billing'
    ) THEN
        EXECUTE 'DROP TRIGGER trg_check_low_budget ON billing.tenant_account';
    END IF;

    CREATE TRIGGER trg_check_low_budget
    AFTER UPDATE ON billing.tenant_account
    FOR EACH ROW
    WHEN (new.current_balance <= (new.balance_limit - (new.balance_limit * 0.25))) 
    EXECUTE FUNCTION billing.fn_v1_check_low_budget();
END
$$;

 

INSERT INTO infrastructure.operation_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",description)
select uuid_generate_v4(),true,false,now(),2,'REQUEST',NULL,NULL,NULL,'Request','Request Operations'
where not exists (select 1 from infrastructure.operation_type where tag = 'REQUEST');

INSERT INTO  infrastructure.operation (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",description,operation_type_id)
select uuid_generate_v4(),true,false,now(),2,'ACCOUNT_LOW_BUDGET',NULL,NULL,NULL,'Account Low Budget','Account Low Budget',
(select id from infrastructure.operation_type where tag = 'REQUEST') 
where not exists (select 1 from infrastructure.operation  where tag = 'ACCOUNT_LOW_BUDGET');



INSERT INTO infrastructure.scheduled_tasks ("name",cron_expression,service_name,created_date,record_guid,created_by,parent_id,tag,last_update_date,last_update_by,is_active,is_deleted,batch_size,service_id,instance_id,description)
select 'AccountLowBudgetJob','0 * * * * ?',NULL,now(), uuid_generate_v4(),2,NULL,'AccountLowBudgetJob',NULL,NULL,true,false,1000,NULL,0,null
where not exists (select 1 from infrastructure.scheduled_tasks where name = 'AccountLowBudgetJob');



INSERT INTO infrastructure.request_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",description) 
select uuid_generate_v4(),true,false,now(),2,'IMMEDIATE',NULL,NULL,NULL,'Immediate','Apply action immediately'
where not exists (select 1 from infrastructure.request_type where tag = 'IMMEDIATE');


INSERT INTO infrastructure.request_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",description) 
select uuid_generate_v4(),true,false,now(),2,'SCHEDULED',NULL,NULL,NULL,'Scheduled','Apply action on specific scheduled date'
where not exists (select 1 from infrastructure.request_type where tag = 'SCHEDULED');



INSERT INTO infrastructure.site 
 (id,record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",description,ip,port) 
 OVERRIDING SYSTEM VALUE 
select 1, uuid_generate_v4(),true,false,now(),2,NULL,NULL,NULL,NULL,'UK','Uk site','125.025.150.11',5000
where not exists (select 1 from infrastructure.site  where name = 'UK');

INSERT INTO infrastructure.server_type (id,record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",description)
OVERRIDING SYSTEM VALUE 
select 1, uuid_generate_v4(),true,false,'2023-10-26 13:53:14.093',2,'PULSAR',NULL,NULL,NULL,'Pulsar',NULL 
where not exists (select 1 from infrastructure.server_type where tag = 'PULSAR');
 
INSERT INTO infrastructure."server" (id,record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,site_id,server_type_id,"name",description)
OVERRIDING SYSTEM VALUE 
select 3,uuid_generate_v4(),true,false,now(),2,'SERVER1',NULL,NULL,NULL,(select id from infrastructure.site  where name = 'UK'),
(select id from infrastructure.server_type where tag= 'PULSAR'),'Server1',''
where not exists (select 1 from infrastructure."server" where tag ='SERVER1');

INSERT INTO infrastructure.service (id,record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,server_id,"name",description)
OVERRIDING SYSTEM VALUE 
select 46,uuid_generate_v4(),true,false,now(),2,'LENDING_CORE',NULL,null,null,(select id from infrastructure."server" where tag = 'SERVER1' ),'LENDING_CORE',' '
where not exists (select 1 from infrastructure.service where tag ='LENDING_CORE');

INSERT INTO infrastructure.instance_type (id,record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",description)
OVERRIDING SYSTEM VALUE 
select 5,uuid_generate_v4(),true,false,now(),2,'GENERAL',NULL,NULL,NULL,'General',NULL 
where not exists (select 1 from infrastructure.instance_type where tag = 'GENERAL');

INSERT INTO infrastructure."instance" 
(id,record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,service_id,instance_type_id,"name",description,namespace_id)
OVERRIDING SYSTEM VALUE 
select 80,uuid_generate_v4(),true,false,now(),2,'LENDING_CORE',NULL,NULL,NULL,(select id from infrastructure.service where tag = 'LENDING_CORE'),
(select id from infrastructure.instance_type where tag ='GENERAL'),'LENDING_CORE','LENDING_CORE',
(select id from infrastructure."namespace" where tag = 'LENDING_CORE_QA')
where not exists (select 1 from infrastructure."instance"  where tag='LENDING_CORE');


INSERT INTO infrastructure."namespace" (id,record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id,"name",description)
OVERRIDING SYSTEM VALUE 
select 18, uuid_generate_v4(),true,false,now(),2,'LENDING_CORE_QA',NULL,NULL,NULL,(select id from "configuration".tenant t where tenant_key ='mtn_cameroon'),'LENDING_CORE_QA','LENDING_CORE_QA'
where not exists (select 1 from infrastructure."namespace" where tag = 'LENDING_CORE_QA');


update infrastructure.scheduled_tasks set instance_id = (select id from infrastructure."instance" where tag ='LENDING_CORE'),
service_id =(select id from infrastructure.service s where tag='LENDING_CORE') 
where tag ='AccountLowBudgetJob';


 INSERT INTO "configuration".smtp_config (record_guid,parent_id,tag,is_active,is_deleted,created_by,created_date,last_update_by,last_update_date,smtp_server,smtp_user,smtp_password,smtp_port,client_id,provider_id,tenant_id,smtp_ssl,from_address,reply_address,service_id,external_tenant_id,external_app_id,client_secret,authentication_type_id)
 select uuid_generate_v4(),NULL,'',true,false,2,now(),NULL,NULL,'smtp.office365.com','no-reply@montyholding.com','AsxcVVfr434321',587,NULL,NULL,(select id from "configuration".tenant t where tenant_key ='mtn_cameroon'),true,'no-reply@montyholding.com',NULL,NULL,NULL,NULL,NULL,null
 where not exists (select 1 from "configuration".smtp_config where smtp_server = 'smtp.office365.com' and tenant_id = (select id from "configuration".tenant t where tenant_key ='mtn_cameroon'));
 
 
 
 
 
INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='FEE_INCOME'),
true, 'ACC-KCCB5FDJ6HFF25', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF25');
 
INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='INTEREST_INCOME'),
true, 'ACC-KCCB5FDJ6HFF26', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF26');

INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='PENALTY_INCOME'),
true, 'ACC-KCCB5FDJ6HFF27', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF27');

INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='WRITE_OFF_EXPENSE'),
true, 'ACC-KCCB5FDJ6HFF28', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF28');

INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='SUSPENSE'),
true, 'ACC-KCCB5FDJ6HFF29', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF29');


INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='FEE_COLLECTED'),
true, 'ACC-KCCB5FDJ6HFF33', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF33');
INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='INTEREST_COLLECTED'),
true, 'ACC-KCCB5FDJ6HFF31', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF31');
INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='PENALTY_COLLECTED'),
true, 'ACC-KCCB5FDJ6HFF32', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF32');




INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='FEE_RECEIVABLE'),
true, 'ACC-KCCB5FDJ6HFF34', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF34');
INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='INTEREST_RECEIVABLE'),
true, 'ACC-KCCB5FDJ6HFF35', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF35');
INSERT INTO billing.tenant_account
(tenant_id, currency_id, account_status_id, account_type_id, is_primary, account_number, last_recharge, current_balance, previous_balance, locked_balance, previous_locked_balance, description, balance_limit,
record_guid, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, is_locked, lock_reason, deactivate_reason, vat_registration_no, payment_terms, is_update_tracker, update_tracker_id, is_template, threshold)
select 
(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),
(select id from "configuration".currency where tag ='US_DOLLARS'),
(select id from billing.account_status where tag='ACTIVE'),
(select id from billing.account_type where tag ='PENALTY_RECEIVABLE'),
true, 'ACC-KCCB5FDJ6HFF36', 0, 0, 0, 0, 0, 'OPENING ACCOUNT', 0, uuid_generate_v4(), true, false, now(), 2, '', null, null, null, false, null, null, null, null, true, null, false, 0
where not exists (select 1 from billing.tenant_account where account_number = 'ACC-KCCB5FDJ6HFF36');



 
 
 
 




CREATE OR REPLACE FUNCTION member.ufn_v1_role_permissions_get(p_tenant_id bigint, p_roles text[])
 RETURNS TABLE(resource text, scope text)
 LANGUAGE plpgsql
AS $function$
DECLARE
     
begin
	
	 
	
    return query select s.resource_name, s.scope_name  from "member"."scope" s 
	inner join "member".scope_role sr   on s.id = sr.scope_id 
	inner join  "member"."role" r on r.id = sr.role_id
	WHERE r.tenant_id = p_tenant_id and r.tag = ANY (p_roles);

END;
$function$
;




DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'history_client_account_account_status_id_fkey'
    ) THEN
        ALTER TABLE billing_history.client_account_history
        DROP CONSTRAINT history_client_account_account_status_id_fkey;
    END IF;

    IF EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'history_client_account_account_type_id_fkey'
    ) THEN
        ALTER TABLE billing_history.client_account_history
        DROP CONSTRAINT history_client_account_account_type_id_fkey;
    END IF;

    IF EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'history_client_account_category_id_fkey'
    ) THEN
        ALTER TABLE billing_history.client_account_history
        DROP CONSTRAINT history_client_account_category_id_fkey;
    END IF;

    IF EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'history_client_account_client_id_fkey'
    ) THEN
        ALTER TABLE billing_history.client_account_history
        DROP CONSTRAINT history_client_account_client_id_fkey;
    END IF;

    IF EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'history_client_account_currency_id_fkey'
    ) THEN
        ALTER TABLE billing_history.client_account_history
        DROP CONSTRAINT history_client_account_currency_id_fkey;
    END IF;
END $$;

 
ALTER TABLE billing_history.client_account_history ALTER COLUMN client_account_id DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN client_id DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN currency_id DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN account_status_id DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN account_type_id DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN account_category_id DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN is_primary DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN account_number DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN last_recharge DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN current_balance DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN previous_balance DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN locked_balance DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN description DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN balance_limit DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN record_guid DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN is_active DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN is_deleted DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN created_date DROP NOT NULL;
ALTER TABLE billing_history.client_account_history ALTER COLUMN created_by DROP NOT NULL;



 INSERT INTO member.service_scope 
 (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scopes,service_id,bypass_authorization,last_sync_realms,new_updates_available,is_auto_sync,last_sync_date)
 select 
	 uuid_generate_v4(),true,false,now(),2,'LENDING_CORE',NULL,null,NULL,null,(select id from infrastructure.service where tag ='LENDING_CORE'),true,NULL,false,true,null
where not exists (select 1 from "member".service_scope where tag = 'LENDING_CORE' );



CREATE OR REPLACE FUNCTION member.ufn_v1_service_scopes_get(p_service_tag character varying)
 RETURNS SETOF member.service_scope
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_service_id int8;
    
begin
	
	select id into v_service_id from infrastructure.service where tag = p_service_tag;
	
    return query select * from "member".service_scope ss where service_id = v_service_id;

END;
$function$
;


INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 
10601,3501007,'Litigated',true,false,true,(select id from "configuration".tenant where tenant_key ='mtn_cameroon' and is_deleted=false and is_active=true),uuid_generate_v4(),2,now(),'LITIGATED',NULL,null,null,true,NULL,null
where not exists (select 1 from "configuration".criteria where id=3501007);


CREATE OR REPLACE FUNCTION member.ufn_v1_service_scopes_create(p_service_tag character varying, p_service_scopes text, p_created_by bigint)
 RETURNS bigint
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_service_id int8;
    v_new_updates_available bool;
begin
	
	select id into v_service_id from infrastructure.service where tag = p_service_tag;
	
    INSERT INTO "member".service_scope
	(record_guid, is_active, is_deleted, created_date, created_by, tag, scopes, service_id)
	VALUES(uuid_generate_v4(), true, false, now(), p_created_by, p_service_tag, p_service_scopes, v_service_id)
	ON CONFLICT (service_id) DO UPDATE
    SET       
        last_update_date = now(),
        last_update_by = p_created_by,
        scopes = p_service_scopes,
		new_updates_available = CASE WHEN service_scope.scopes = p_service_scopes THEN false ELSE true end;
	

	select new_updates_available into v_new_updates_available from "member".service_scope where service_id = v_service_id limit 1;
		IF v_new_updates_available THEN
                PERFORM  member.fn_v1_scopes_parse_json_merge(p_service_tag, (select value from "configuration".global_configuration where key='System_User' order by id limit 1)::bigint);
				update "member".service_scope set new_updates_available = false where service_id = v_service_id;
        END IF;
	
return v_service_id;

END;
$function$
;

INSERT INTO "configuration".global_configuration ("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,is_template,service_id)
select 'TENANT_ACCOUNT_EMAIL','amin.haddad@montymobile.com',true,false,NULL,NULL,NULL,false,NULL,NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),uuid_generate_v4(),2,now(),NULL,NULL,NULL,NULL,NULL,NULL,false,null
where not exists (select 1 from "configuration".global_configuration  where "key" = 'TENANT_ACCOUNT_EMAIL' and tenant_id= (select id from "configuration".tenant where tenant_key ='mtn_cameroon'));



INSERT INTO billing.account_status (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by) 
select uuid_generate_v4(),true,false,now(),2,'UNDER_LITIGATION',NULL,NULL,null
where not exists (select 1 from billing.account_status  where tag = 'UNDER_LITIGATION');



INSERT INTO billing.account_status (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by) 
select uuid_generate_v4(),true,false,now(),2,'CLOSED',NULL,NULL,null
where not exists (select 1 from billing.account_status  where tag = 'CLOSED');


INSERT INTO "configuration".global_configuration ("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,is_template,service_id)
select
'MTN_CAMEROON_MAIN_LOAN_TAG','MAIN_LOAN',true,false,NULL,NULL,NULL,false,NULL,NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),uuid_generate_v4(),2,now(),NULL,NULL,NULL,NULL,NULL,NULL,false,null
where not exists (select 1 from "configuration".global_configuration where key = 'MTN_CAMEROON_MAIN_LOAN_TAG' and tenant_id =(select id from "configuration".tenant where tenant_key ='mtn_cameroon'));


INSERT INTO "configuration".criteria_type(id,"name",description,created_by,is_active,is_deleted,tag,record_guid,created_date,parent_id,last_update_date,last_update_by,is_editable)
OVERRIDING SYSTEM VALUE 
select 100,'client','client',2,true,false,'CLIENT',uuid_generate_v4(),now(),NULL,null,null,true
where not exists (select 1 from "configuration".criteria_type where tag = 'CLIENT');

INSERT INTO "configuration".criteria_category(id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description) 
OVERRIDING SYSTEM VALUE 
select 102,'client type',2,(select id from "configuration".criteria_type where tag ='CLIENT'),true,false,false,uuid_generate_v4(),now(),'CLIENT_TYPE',NULL,NULL,NULL,NULL,null
where not exists (select 1 from "configuration".criteria_category where tag ='CLIENT_TYPE');

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
OVERRIDING SYSTEM VALUE 
select (select id from "configuration".criteria_category where tag ='CLIENT_TYPE'),03102001,'Subscriber',true,false,false,(select id from "configuration".tenant where tenant_key ='mtn_cameroon'),uuid_generate_v4(),2,now(),'SUBSCRIBER',NULL,NULL,NULL,true,NULL,null
where not exists (select 1 from "configuration".criteria where tag = 'SUBSCRIBER');


INSERT INTO "configuration".global_configuration 
("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,is_template,service_id) 
select 'DB_ACCESS_KEY','GSoU5FBu1AKyBWZCv2f_Na3KFwnIgFWaE8ex5SDHdM1KKAPFetbuzaRxTeL4Eops.Sg_DTyawcs0oRF37fN6XDUGXEDaW.fQEj8NYyIAXmxXmFmSumxL1YCuL1bXKMmrAjnrMamL4fpjEVWdivAkSd',
true,false,NULL,NULL,NULL,false,'',NULL,NULL,'',(select id from "configuration".tenant where tenant_key='mtn_cameroon'),
uuid_generate_v4(),2,now(),NULL,NULL,NULL,NULL,NULL,NULL,false,null
where not exists (select 1 from "configuration".global_configuration where key = 'DB_ACCESS_KEY' and tenant_id = (select id from "configuration".tenant where tenant_key='mtn_cameroon'));


CREATE OR REPLACE PROCEDURE member.usp_get_or_create_client_by_msisdn(
    IN p_tenant_id bigint,
    IN p_db_access_key text,
    IN p_user_id bigint,
    IN p_msisdn character varying,
    OUT v_result bigint[],
    OUT v_message character varying,
    OUT v_error_code character varying
)
LANGUAGE plpgsql
AS $procedure$
DECLARE
    v_access_granted boolean;
    v_client_id bigint;
    v_client_type_id bigint;
    v_client_category_id bigint;
BEGIN 
    v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
    IF v_access_granted THEN
        -- Check if client exists by MSISDN
        SELECT cl.id INTO v_client_id
        FROM member.client cl
        JOIN member.contact co ON cl.id = co.client_id
        WHERE co.mobile_number = p_msisdn;

        IF v_client_id IS NOT NULL THEN
            -- Client exists, return the id
            v_result := ARRAY[v_client_id];
            v_message := 'Client found.';
            v_error_code := '0';
        ELSE
            -- Get client_type_id
            SELECT c.id INTO v_client_type_id
            FROM configuration.criteria c
            JOIN configuration.criteria_category cc ON c.criteria_category_id = cc.id
            WHERE c.tag = 'SUBSCRIBER'
              AND cc.tag = 'CLIENT_TYPE'
              AND c.tenant_id = p_tenant_id
            LIMIT 1;
  
            -- Get client_category_id
            SELECT id INTO v_client_category_id
            FROM member.client_category
            WHERE tag = 'DEFAULT' and tenant_id = p_tenant_id
            LIMIT 1; 
           
            -- Insert new client
            INSERT INTO member.client (tenant_id, client_type_id, client_category_id, is_active, is_deleted, created_date, created_by, record_guid)
            VALUES (p_tenant_id, v_client_type_id, v_client_category_id, true, false, now(), 2, uuid_generate_v4())
            RETURNING id INTO v_client_id; 
 
            -- Insert new contact
            INSERT INTO member.contact (client_id, mobile_number, is_active, is_deleted, created_date, created_by, record_guid)
            VALUES (v_client_id, p_msisdn, true, false, now(), 2, uuid_generate_v4());

            -- Return new client id
            v_result := ARRAY[v_client_id];
            v_message := 'New client created.';
            v_error_code := '0';
        END IF;
    ELSE
        v_message := 'Access Denied';
        v_error_code := '1';
        v_result := NULL;
    END IF;

EXCEPTION
    WHEN OTHERS THEN
        DECLARE sp_name text;
        BEGIN
            GET STACKED DIAGNOSTICS sp_name = PG_CONTEXT;
            CALL log.sp_log_error(SQLERRM, SQLSTATE, sp_name, p_user_id);
        END;
        v_error_code := SQLSTATE;
        v_message := 'Something went wrong.' || SQLERRM;
        v_result := NULL;
END;
$procedure$;


INSERT INTO "member"."class"
(record_guid, parent_client_id, class_name, description, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, min_range, max_range)
select uuid_generate_v4(), null, 'Platinum Plus', 'Top-tier membership with premium benefits.', true, false, now(), 2 , '0', null, null, null, 0, 10000
where not exists (select 1 from "member"."class" where class_name = 'Platinum Plus' and tag = '0');

INSERT INTO "member"."class"
(record_guid, parent_client_id, class_name, description, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, min_range, max_range)
select uuid_generate_v4(), null, 'Platinum', 'Exclusive membership with advanced features.', true, false, now(), 2 , '1', null, null, null, 0, 1500
where not exists (select 1 from "member"."class" where class_name = 'Platinum' and tag = '1');

INSERT INTO "member"."class"
(record_guid, parent_client_id, class_name, description, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, min_range, max_range)
select uuid_generate_v4(), null, 'Gold', 'Preferred membership with added advantages.', true, false, now(), 2 , '2', null, null, null, 0, 500
where not exists (select 1 from "member"."class" where class_name = 'Gold' and tag = '2');

INSERT INTO "member"."class"
(record_guid, parent_client_id, class_name, description, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, min_range, max_range)
select uuid_generate_v4(), null, 'Silver', 'Standard membership with core benefits.', true, false, now(), 2 , '3', null, null, null, 0, 250
where not exists (select 1 from "member"."class" where class_name = 'Silver' and tag = '3');

INSERT INTO "member"."class"
(record_guid, parent_client_id, class_name, description, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, min_range, max_range)
select uuid_generate_v4(), null, 'Bronze', 'Basic membership with limited features.', true, false, now(), 2 , '4', null, null, null, 0, 150
where not exists (select 1 from "member"."class" where class_name = 'Bronze' and tag = '4');

INSERT INTO "member"."class"
(record_guid, parent_client_id, class_name, description, is_active, is_deleted, created_date, created_by, tag, parent_id, last_update_date, last_update_by, min_range, max_range)
select uuid_generate_v4(), null, 'Basics', 'Entry-level membership for new users.', true, false, now(), 2 , '5', null, null, null, 0, 100
where not exists (select 1 from "member"."class" where class_name = 'Basics' and tag = '5');


alter table billing.ledger_entry add column if not exists jv_id character varying;


CREATE OR REPLACE FUNCTION billing.fn_get_latest_jv_sequence(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_year character varying)
RETURNS INTEGER LANGUAGE plpgsql
AS $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then 
		return (
        	select COALESCE(MAX(CAST(SUBSTRING(jv_id from 9) as INTEGER)), 0) +1
       		from billing.ledger_entry
        	where jv_id like 'JV-' || p_year || '-%'
    	); 
	else
		raise exception 'Could not generate JvId, Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;


alter table "catalog".item_info add column if not exists daily_limit numeric;
alter table "catalog".item_info add column if not exists monthly_limit numeric;
alter table "catalog".item_info add column if not exists daily_max_count int;
alter table "catalog".item_info add column if not exists monthly_max_count int;

alter table billing.tenant_account add column if not exists reference_balance numeric;



DROP TRIGGER IF EXISTS trg_check_low_budget ON billing.tenant_account;

CREATE TRIGGER trg_check_low_budget
AFTER UPDATE ON billing.tenant_account
FOR EACH ROW
WHEN (
    (
        (OLD.current_balance > NEW.reference_balance * 0.25 AND NEW.current_balance <= NEW.reference_balance * 0.25)
     OR (OLD.current_balance > NEW.reference_balance * 0.10 AND NEW.current_balance <= NEW.reference_balance * 0.10)
    )
    AND NEW.account_type_id = (
        SELECT id FROM billing.account_type WHERE tag = 'CASH'
    )
)
EXECUTE FUNCTION billing.fn_v1_check_low_budget();

 

CREATE OR REPLACE FUNCTION billing.fn_v1_check_low_budget()
 RETURNS trigger
 LANGUAGE plpgsql
AS $function$
DECLARE
    cash_account_type_id bigint;
begin
	select id into cash_account_type_id
   	from billing.account_type
   	where tag = 'CASH';
   
   	if new.account_type_id = cash_account_type_id then
   		perform infrastructure.fn_v1_request_add(p_created_by => NEW.created_by,
										p_request_type_tag => 'IMMEDIATE',
										p_payload => json_build_object('TenantAccountId', NEW.id, 'TenantId', NEW.tenant_id)::jsonb,
										p_operation_tag => 'ACCOUNT_LOW_BUDGET',
										p_tenant_id => NEW.tenant_id,
										p_external_id => NEW.id::character varying,
										p_request_source_name => 'billing.check_low_budget',
										p_priority => 1,
										p_scheduled_date => CURRENT_TIMESTAMP AT TIME ZONE 'UTC'
										);  
   	end if;
    
    RETURN NEW;
EXCEPTION
    WHEN OTHERS then 
      DECLARE
            sp_context text;
        BEGIN
            GET STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            CALL "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, null);
        RETURN NEW;
	   END;
END;
$function$
;



create or replace function catalog.fn_v1_get_loan_summary(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_msisdn text)
returns table (
    total_loan_amount decimal,
    total_loans bigint,
    avg_days_to_repay decimal
) 
LANGUAGE plpgsql
as $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then
		return QUERY
    		with loan_info as (
        		select
            		ld.loan_id,
            		ld.loan_amount,
            		ld.loan_date,
            		(
                		select max(rf.date)
                		from (
                    		select
                        		r.date,
                        		sum(r.amount) over (partition by r.loan_id order by r.date) as cumulative_amount
                    		from momokash.refund_data r
                    		where r.loan_id = ld.loan_id
                		) rf
                		where rf.cumulative_amount >= ld.loan_amount
            		) as paid_off_date
        		from momokash.loan_data ld
        		where ld.msisdn = p_msisdn
    		)
    		select
        		sum(loan_amount)::decimal as total_loan_amount,
        		count(*) as total_loans,
        		AVG((paid_off_date - loan_date))::decimal as avg_days_to_repay 
    		from loan_info 
  			where paid_off_date is not null; 
	else
		raise exception 'Could not get loan summary, Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;


alter table "transaction".transaction_header_info add column if not exists eligible_amount numeric;


alter table billing.ledger_entry add column if not exists tenant_account_id bigint;
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.table_constraints tc
        WHERE tc.constraint_type = 'FOREIGN KEY'
          AND tc.table_name = 'ledger_entry'
          AND tc.constraint_schema = 'billing'
          AND tc.constraint_name = 'fk_ledger_tenant_account'
    ) THEN
        ALTER TABLE billing.ledger_entry
        ADD CONSTRAINT fk_ledger_tenant_account
        FOREIGN KEY (tenant_account_id)
        REFERENCES billing.tenant_account(id);
    END IF;
END $$;




ALTER TABLE billing.ledger_entry
DROP CONSTRAINT IF EXISTS ledger_entry_transaction_id_fkey;

ALTER TABLE billing.ledger_entry
ADD CONSTRAINT fk_ledger_entry_transaction_id
FOREIGN KEY (transaction_id)
REFERENCES transaction.transaction_header(id);







CREATE OR REPLACE FUNCTION transaction.ufn_v1_get_requests_report(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying, p_request_id character varying, p_msisdn character varying, p_date_from timestamp without time zone, p_date_to timestamp without time zone, p_page_index integer, p_page_size integer)
 RETURNS TABLE(transaction_header_id bigint, request_id character varying, msisdn character varying, created_date timestamp without time zone, loan_amount numeric, interest numeric, interest_rate numeric, loan_status character varying, total_count bigint)
 LANGUAGE plpgsql
AS $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then
		return QUERY
		select th.id as transaction_header_id, th.external_id as request_id, con.mobile_number as msisdn, th.created_date as created_date,
		tl_main_loan.item_total_price as loan_amount, tl_interest.item_total_price as interest, item.interest_percentage as interest_rate, cri.tag as loan_status,
		count(*) OVER() as total_count
		from "transaction".transaction_header th 
		join "member".client c on (c.id = th.client_id)
		join "member".contact con on (con.client_id = c.id)
		join "transaction".transaction_line tl_main_loan on (tl_main_loan.transaction_header_id = th.id and tl_main_loan.item_name = p_loan_tag) 
		join "transaction".transaction_line tl_interest on (tl_interest.transaction_header_id = th.id and tl_interest.item_name = 'INTEREST PAYABLE') 
		join "catalog".item item  on (tl_interest.item_source_id = item.id)
		join "configuration".criteria cri  on (cri.id = th.status_id)
		where th.is_deleted =false and th.is_active =true and c.is_deleted =false and c.is_active =true
		and con.is_deleted =false and con.is_active =true and tl_main_loan.is_active =true and tl_main_loan.is_deleted =false and 
		tl_interest.is_active =true and tl_interest.is_deleted =false 
		and c.tenant_id = p_tenant_id and th.tenant_id = p_tenant_id
		and (p_request_id is null or th.external_id = p_request_id)
		and (p_msisdn is null or con.mobile_number = p_msisdn)
		and (p_date_from is null or th.created_date >= p_date_from)
		and (p_date_to is null or th.created_date <= p_date_to)
		order by created_date desc
		LIMIT p_page_size
        OFFSET (p_page_index - 1) * p_page_size;
	else
		raise exception 'Could not get requests report, Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;
 

create or replace function transaction.ufn_v1_get_requests_count_by_status(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying,
p_date_from timestamp, p_date_to timestamp, p_status_tags character varying)
returns bigint
language plpgsql
as $function$
declare
	v_access_granted boolean;
	v_total_count bigint;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then
		select count(1) into v_total_count from "transaction".transaction_header th 
		join "configuration".criteria c on (th.status_id = c.id)
		join "transaction".transaction_line tl_main_loan on (tl_main_loan.transaction_header_id = th.id and tl_main_loan.item_name = p_loan_tag) 
		where c.tag = any(string_to_array(p_status_tags, ',')) and th.is_deleted = false and th.is_active = true and c.tenant_id = p_tenant_id and th.tenant_id = p_tenant_id 
		and (p_date_from is null or th.created_date >= p_date_from)
		and (p_date_to is null or th.created_date <= p_date_to); 
		return v_total_count; 
	else
		raise exception 'Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;

 

create or replace function billing.ufn_v1_get_tenant_monitoring_by_account_type(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying,
p_date_from timestamp, p_date_to timestamp, account_type_tag character varying)
returns table (debit numeric, credit numeric, created_date timestamp, description text, jv_id character varying)
language plpgsql
as $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then 
		return query 
		select le.debit, le.credit, le.created_date, le.description , le.jv_id  from billing.ledger_entry le 
		join billing.tenant_account ta on (le.tenant_account_id = ta.id)
		join billing.account_type at2  on (ta.account_type_id = at2.id and at2.tag= account_type_tag) 
		where
		(p_date_from is null or le.created_date >= p_date_from)
		and (p_date_to is null or le.created_date <= p_date_to)
		order by le.created_date desc;  
	else
		raise exception 'Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;

create or replace function billing.ufn_v1_get_ledger_account_balance_by_tags(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying,
p_date_from timestamp, p_date_to timestamp, account_type_tags character varying)
returns numeric
language plpgsql
as $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then 
 	    return( 
		select sum(debit)- sum(credit) from billing.ledger_entry le 
		join billing.tenant_account ta on (le.tenant_account_id=ta.id and tenant_id = p_tenant_id)
		join billing.account_type at2 on (at2.id = ta.account_type_id)
		join "catalog".item i on (i.id = le.item_id)
		where 
		(p_loan_tag is null or i.tag = p_loan_tag)
		and (p_date_from is null or le.created_date >= p_date_from)
		and (p_date_to is null or le.created_date <= p_date_to)
		and (account_type_tags is null or at2.tag = any(string_to_array(account_type_tags, ','))) 
		);
	else
		raise exception 'Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;
 


DROP FUNCTION if exists billing.fn_v1_get_ledger_tenant_accounts_receivables(text, int8, int8, varchar, timestamp, timestamp, varchar);
DROP FUNCTION if exists billing.fn_v1_get_ledger_tenant_accounts_profit_collected(text, int8, int8, varchar, timestamp, timestamp, varchar);
DROP FUNCTION if exists billing.fn_v1_get_ledger_account_balance_by_tag(text, int8, int8, varchar, timestamp, timestamp, varchar);


create or replace function billing.ufn_v1_get_ledger_loan_amount_collected(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying,
p_date_from timestamp, p_date_to timestamp)
returns numeric
language plpgsql
as $function$
declare
	v_access_granted boolean; 
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then   
		return( 
		select sum(credit) from billing.ledger_entry le 
		join billing.tenant_account ta on (le.tenant_account_id = ta.id and ta.tenant_id = p_tenant_id)
		join "catalog".item i on (i.id = le.item_id)
		join billing.account_type at2 on (at2.id = ta.account_type_id)
		where at2.tag ='LOAN_RECEIVABLE' 
		and (p_loan_tag is null or (i.tag = p_loan_tag and i.is_deleted=false and i.is_active=true))
		and (p_date_from is null or le.created_date >= p_date_from)
		and (p_date_to is null or le.created_date <= p_date_to)); 
	else
		raise exception 'Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;


INSERT INTO "configuration".criteria_category (id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description)
select 10603,'transaction payment status',2,(select id from "configuration".criteria_type where tag = 'TRANSACTION' ),true,false,false,uuid_generate_v4(),now(),'TRANSACTION_PAYMENT_STATUS',NULL,NULL,NULL,NULL,null
where not exists (select 1 from  "configuration".criteria_category where tag ='TRANSACTION_PAYMENT_STATUS');

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10603,23001,'Timeout',true,false,false,3,uuid_generate_v4(),2,now(),'TIMEOUT',NULL,NULL,NULL,true,NULL,null
where not exists (select 1 from  "configuration".criteria where id= 23001);

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10603,23002,'Refunded',true,false,false,3,uuid_generate_v4(),2,now(),'REFUNDED',NULL,NULL,NULL,true,NULL,NULL
where not exists (select 1 from  "configuration".criteria where id= 23002);

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10603,23003,'Failed',true,false,false,3,uuid_generate_v4(),2,now(),'FAILED',NULL,NULL,NULL,true,NULL,NULL
where not exists (select 1 from  "configuration".criteria where id=23003 );

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10603,23004,'Success',true,false,false,3,uuid_generate_v4(),2,now(),'SUCCESS',NULL,NULL,NULL,true,NULL,NULL
where not exists (select 1 from  "configuration".criteria where id=23004 );

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10603,23005,'Canceled',true,false,false,3,uuid_generate_v4(),2,now(),'CANCELED',NULL,NULL,NULL,true,NULL,NULL
where not exists (select 1 from  "configuration".criteria where id= 23005);

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10603,23006,'Pending',true,false,false,3,uuid_generate_v4(),2,now(),'PENDING',NULL,NULL,NULL,true,NULL,NULL
where not exists (select 1 from  "configuration".criteria where id= 23006);



INSERT INTO "configuration".criteria_category (id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description) 
select 10604,'transaction payment type',2,3,true,false,false,uuid_generate_v4(),now(),'TRANSACTION_PAYMENT_TYPE',NULL,NULL,NULL,NULL,null
where not exists (select 1 from  "configuration".criteria_category  where id = 10604);




INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10604,310604001,'Partially Amount',true,false,false,3,uuid_generate_v4(),2,now(),'PARTIALLYAMOUNT',NULL,NULL,NULL,true,null,NULL 
where not exists (select 1 from "configuration".criteria where id = 310604001);

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10604,310604002,'Partially Evenly',true,false,false,3,uuid_generate_v4(),2,now(),'PARTIALLYEVENLY',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where id =  310604002);

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10604,310604003,'Partially Items',true,false,false,3,uuid_generate_v4(),2,now(),'PARTIALLYITEMS',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where id = 310604003 );

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10604,310604004,'Fully',true,false,false,3,uuid_generate_v4(),2,now(),'FULLY',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where id =  310604004);
INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10604,310604005,'Sale Internal',true,false,false,3,uuid_generate_v4(),2,now(),'SALE_INTERNAL',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where id =  310604005);
INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 10604,310604006,'Sale',true,false,true,3,uuid_generate_v4(),2,now(),'SALE',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where id = 310604006);



alter table "transaction".transaction_header_info add column if not exists class_id bigint;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.table_constraints tc
        WHERE tc.constraint_type = 'FOREIGN KEY'
          AND tc.table_schema = 'transaction'
          AND tc.table_name = 'transaction_header_info'
          AND tc.constraint_name = 'fk_transaction_header_info_class_id'
    ) THEN
        ALTER TABLE "transaction".transaction_header_info
        ADD CONSTRAINT fk_transaction_header_info_class_id
        FOREIGN KEY (class_id)
        REFERENCES member.class(id);
    END IF;
END$$;



CREATE OR REPLACE FUNCTION transaction.ufn_v1_get_loans_total_amount_per_class(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying, p_date_from timestamp without time zone, p_date_to timestamp without time zone, p_class_id bigint)
 RETURNS TABLE(class_id bigint, class_name character varying, total_amount numeric)
 LANGUAGE plpgsql
AS $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then 
		return query 
		select c.id, c.class_name, SUM (tl.item_total_price) as total_amount 
		from "transaction".transaction_header th
			join "transaction".transaction_header_info thi on(th.id = thi.transaction_header_id)
			join "transaction".transaction_line tl on (tl.transaction_header_id = th.id and tl.item_name = p_loan_tag)
			join "member"."class" c on(c.id = thi.class_id)
		where
			(p_class_id is null or c.id = p_class_id)
			and (p_date_from is null or th.created_date >= p_date_from)
			and (p_date_to is null or th.created_date <= p_date_to)
		group by c.id, c.class_name;  
	else
		raise exception 'Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;






CREATE OR REPLACE FUNCTION transaction.ufn_v1_get_loans_recovery_rate_per_class(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying, p_date_from timestamp without time zone, p_date_to timestamp without time zone, p_class_id bigint)
 RETURNS TABLE(class_id bigint, recovery_rate numeric)
 LANGUAGE plpgsql
AS $function$
declare
    v_access_granted boolean;
begin
    v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
    
    if v_access_granted then 
        return query 
        with filtered_transactions as (
            select th.id, tl.item_total_price, c.id as class_id
            from "transaction".transaction_header th
            join "transaction".transaction_header_info thi on th.id = thi.transaction_header_id
			join "transaction".transaction_line tl on (tl.transaction_header_id = th.id and tl.item_name = p_loan_tag)
            join "member"."class" c on c.id = thi.class_id
            where (p_class_id is null or c.id = p_class_id)
                and (p_date_from is null or th.created_date >= p_date_from)
                and (p_date_to is null or th.created_date <= p_date_to)
        ),
        payments as (
            select tp.transaction_header_id, sum(tp.amount) as paid_amount
            from "transaction".transaction_payment tp
            join billing.tenant_account ta on (tp.destination_tenant_account_id = ta.id)
            join billing.account_type at2 on (ta.account_type_id = at2.id and at2.tag = 'CASH')
            group by tp.transaction_header_id
        ),
        aggregated as (
            select 
                ft.class_id as class_id,
                sum(ft.item_total_price) as item_total_price,
                sum(coalesce(p.paid_amount, 0)) as total_paid
            from filtered_transactions ft
            left join payments p on ft.id = p.transaction_header_id
            group by ft.class_id
        )
        select 
            aggregated.class_id, case when item_total_price > 0 then ROUND(LEAST((total_paid / item_total_price) * 100, 100), 2)  else 0 end as recovery_rate
        from aggregated;
    else
        raise exception 'Access Denied.';
    end if;

exception
    when others then
        declare sp_context text;
        begin
            get stacked diagnostics sp_context = pg_context;
            call "log".sp_log_error(sqlerrm, sqlstate, sp_context, p_user_id);
        end;
        raise exception '%', sqlerrm;  
end;
$function$
;




create or replace function transaction.ufn_v1_get_bad_debt_old(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying,
p_date_from timestamp, p_date_to timestamp)
returns numeric
language plpgsql
as $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then 
		return (
            with filtered_headers as (
                select th.id, th.total_amount
                from "transaction".transaction_header th
                join "configuration".criteria c on c.id = th.status_id
                where c.tag = 'LITIGATED'
                    and (p_date_from is null or th.created_date >= p_date_from)
                    and (p_date_to is null or th.created_date <= p_date_to)
            ),
            total_paid as (
                select tp.transaction_header_id, sum(tp.amount) as paid_amount
                from "transaction".transaction_payment tp
                where tp.transaction_header_id in (select id from filtered_headers)
                group by tp.transaction_header_id
            )
            select 
                coalesce(sum(fh.total_amount), 0) - coalesce(sum(tp.paid_amount), 0)
            from filtered_headers fh
            left join total_paid tp on fh.id = tp.transaction_header_id
        );
	else
		raise exception 'Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;
 
CREATE OR REPLACE FUNCTION transaction.ufn_v1_get_bad_debt(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying, p_date_from timestamp without time zone, p_date_to timestamp without time zone)
 RETURNS numeric
 LANGUAGE plpgsql
AS $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then 
		return(
			select sum(ca.current_balance)
			from billing.client_account ca
			join billing.account_status as2 on as2.id = ca.account_status_id
			join billing.account_type at2 on at2.id = ca.account_type_id 
			where as2.tag = 'UNDER_LITIGATION' and at2.tag='LOAN_PAYABLE'
			and (p_date_from is null or ca.last_update_date >= p_date_from)
			and (p_date_to is null or ca.last_update_date <= p_date_to)
        );
	else
		raise exception 'Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;


CREATE OR REPLACE FUNCTION billing.ufn_v1_get_ledger_status_by_account_type_tag(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying, p_account_type_tag character varying, p_date_from timestamp without time zone, p_date_to timestamp without time zone)
 RETURNS TABLE(current_balance numeric, reference_balance numeric, created_date timestamp without time zone, total_debit numeric, total_credit numeric, transaction_count bigint)
 LANGUAGE plpgsql
AS $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then
		return QUERY
		select max(ta.current_balance) as current_balance,max(ta.reference_balance) as reference_balance, max(ta.created_date) as created_date, SUM(le.debit) as total_debit, SUM(le.credit) as total_credit, count(1) as transaction_count
		from billing.ledger_entry le 
			join billing.tenant_account ta on (le.tenant_account_id = ta.id and ta.tenant_id= p_tenant_id)
			join billing.account_type at2 on (at2.id = ta.account_type_id and at2.tag= p_account_type_tag)
			where (p_loan_tag is null or (le.item_id = (select id from "catalog".item i where i.tag = p_loan_tag)))
				and le.is_active= true and le.is_deleted = false
				and (p_date_from is null or le.created_date >= p_date_from)
				and (p_date_to is null or le.created_date <= p_date_to); 
	else
		raise exception 'Could not get ledger status by account type tag, Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;


CREATE OR REPLACE FUNCTION transaction.ufn_v1_get_distributed_loan_amount(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying, p_date_from timestamp without time zone, p_date_to timestamp without time zone, p_page_index int, p_page_size int)
 RETURNS TABLE(created_date timestamp, msisdn character varying, amount_distributed numeric, status character varying, transaction_reference character varying, total_count bigint)
 LANGUAGE plpgsql
AS $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then
		return QUERY
		select th.created_date as created_date, c2.mobile_number as msisdn, tl.item_total_price as amount_distributed, cri.tag as status, th.external_id as transaction_reference, COUNT(1) OVER() AS total_count 
		from "transaction".transaction_header th 
			join "member".client c on (c.id=th.client_id)
			join "member".contact c2 on (c2.client_id = c.id)
			join "configuration".criteria cri on (cri.id = th.status_id)
			join "transaction".transaction_line tl on (tl.transaction_header_id = th.id and item_name = p_loan_tag)
			where (p_date_from is null or th.created_date >= p_date_from) and (p_date_to is null or th.created_date <= p_date_to)
			order by th.created_date desc
			LIMIT p_page_size OFFSET (p_page_index - 1) * p_page_size;
	else
		raise exception 'Could not get distributed loan amount, Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;


CREATE OR REPLACE FUNCTION transaction.ufn_v1_get_collected_loan_amount(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying, p_date_from timestamp without time zone, p_date_to timestamp without time zone, p_page_index int, p_page_size int)
 RETURNS TABLE(created_date timestamp, collected_amount decimal, collection_reason character varying, total_collected_amount decimal, total_count bigint)
 LANGUAGE plpgsql
AS $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then
		return QUERY
		select tp.created_date as created_date, tp.amount as collected_amount, tp.description as collection_reason, SUM(tp.amount) OVER () AS total_collected_amount, COUNT(1) OVER() AS total_count 
		from "transaction".transaction_payment tp 
		where (p_date_from is null or tp.created_date >= p_date_from) and (p_date_to is null or tp.created_date <= p_date_to)
			LIMIT p_page_size OFFSET (p_page_index - 1) * p_page_size;
	else
		raise exception 'Could not get collected loan amount, Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;



create or replace function transaction.ufn_v1_get_tenant_lent_amount(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying, p_date_from timestamp without time zone, p_date_to timestamp without time zone)
returns decimal
LANGUAGE plpgsql
AS $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then
		return (
		select  COALESCE(SUM(tl.item_total_price), 0) from "transaction".transaction_header th 
		join "transaction".transaction_line tl on (tl.transaction_header_id = th.id and tl.item_name = p_loan_tag)
		where th.is_active = true and th.is_deleted =false
		and (p_date_from is null or th.created_date >= p_date_from) and (p_date_to is null or th.created_date <= p_date_to)); 
	else
		raise exception 'Could not get tenant lent amount, Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;


CREATE OR REPLACE FUNCTION billing.ufn_v1_get_profit(p_db_access_key text, p_user_id bigint, p_tenant_id bigint, p_loan_tag character varying,p_date_from timestamp without time zone, p_date_to timestamp without time zone)
 RETURNS TABLE(total_revenue numeric, total_cost numeric, net_profit numeric, profit_margin numeric)
 LANGUAGE plpgsql
AS $function$
declare
	v_access_granted boolean;
begin
	v_access_granted := configuration.fn_v1_check_db_access(p_tenant_id, p_db_access_key);
	if v_access_granted then
		return QUERY
		SELECT
    		SUM(CASE WHEN at2.tag IN ('INTEREST_COLLECTED', 'FEE_COLLECTED', 'PENALTY_COLLECTED') THEN le.debit ELSE 0 END) AS total_revenue,
    		SUM(CASE WHEN at2.tag = 'LOAN_RECEIVABLE' THEN le.debit - le.credit ELSE 0 END) AS total_cost,
    		SUM(CASE WHEN at2.tag IN ('INTEREST_COLLECTED', 'FEE_COLLECTED', 'PENALTY_COLLECTED') THEN le.debit ELSE 0 END) -
    		SUM(CASE WHEN at2.tag = 'LOAN_RECEIVABLE' THEN le.debit - le.credit ELSE 0 END) AS net_profit,
    		CASE 
                WHEN SUM(CASE WHEN at2.tag IN ('INTEREST_COLLECTED', 'FEE_COLLECTED', 'PENALTY_COLLECTED') THEN le.debit ELSE 0 END) = 0 
                THEN 0
                ELSE ROUND((
                    (
                        SUM(CASE WHEN at2.tag IN ('INTEREST_COLLECTED', 'FEE_COLLECTED', 'PENALTY_COLLECTED') THEN le.debit ELSE 0 END) -
                        SUM(CASE WHEN at2.tag = 'LOAN_RECEIVABLE' THEN le.debit - le.credit ELSE 0 END)
                    ) / 
                    SUM(CASE WHEN at2.tag IN ('INTEREST_COLLECTED', 'FEE_COLLECTED', 'PENALTY_COLLECTED') THEN le.debit ELSE 0 END)
                ) * 100, 2)
            END AS profit_margin 
		FROM billing.ledger_entry le
			JOIN billing.tenant_account ta ON le.tenant_account_id = ta.id AND ta.tenant_id = 3
			JOIN "catalog".item i ON i.id = le.item_id
			JOIN billing.account_type at2 ON at2.id = ta.account_type_id
		WHERE at2.tag IN ('LOAN_RECEIVABLE', 'INTEREST_COLLECTED', 'FEE_COLLECTED', 'PENALTY_COLLECTED')
			and (p_loan_tag is null or (i.tag = p_loan_tag and i.is_deleted=false and i.is_active=true))
			and (p_date_from is null or le.created_date >= p_date_from)
			and (p_date_to is null or le.created_date <= p_date_to);
	else
		raise exception 'Could not get profit, Access Denied.';
	end if;
exception
    when others then
        declare sp_context text;
        begin
            get STACKED DIAGNOSTICS sp_context = PG_CONTEXT;
            call "log".sp_log_error(SQLERRM, SQLSTATE, sp_context, p_user_id);
        end; 
        raise exception '%', sqlerrm;  
end;
$function$
;



INSERT INTO infrastructure.service (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,server_id,"name",description) 
select uuid_generate_v4(),true,false,now(),2,'MEMBER',NULL,null,null,(select id from infrastructure."server" where tag ='SERVER1'),'MEMBER','non pulsar'
where not exists (select 1 from infrastructure.service where tag = 'MEMBER');


INSERT INTO "member".service_scope (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scopes,service_id,bypass_authorization,new_updates_available,is_auto_sync,last_sync_date) 
 select uuid_generate_v4(),true,false,now(),2,'MEMBER',NULL,null,null,'[ { "Name": "member:rolecategory", "Scopes": [ { "Name": "member:rolecategory:getall:get", "Url": "member/api/admin/v1/rolecategory/get-all" }, { "Name": "member:rolecategory:getbyid:get", "Url": "member/api/admin/v1/rolecategory" }, { "Name": "member:rolecategory:add:post", "Url": "member/api/admin/v1/rolecategory/add" }, { "Name": "member:rolecategory:update:put", "Url": "member/api/admin/v1/rolecategory" }, { "Name": "member:rolecategory:delete:delete", "Url": "member/api/admin/v1/rolecategory" }, { "Name": "member:rolecategory:assignroles:post", "Url": "member/api/admin/v1/rolecategory/assign-roles" }, { "Name": "member:rolecategory:unassignroles:post", "Url": "member/api/admin/v1/rolecategory/unassign-roles" } ] }, { "Name": "member:address", "Scopes": [ { "Name": "member:address:get-all:get", "Url": "member/api/v1/address/getall" }, { "Name": "member:address:client:get", "Url": "member/api/v1/address/client" }, { "Name": "member:address:post", "Url": "member/api/v1/address" }, { "Name": "member:address:put", "Url": "member/api/v1/address" }, { "Name": "member:address:delete", "Url": "member/api/v1/address" } ] }, { "Name": "member:auth", "Scopes": [ { "Name": "member:auth:logout:post", "Url": "member/api/v1/auth/logout" }, { "Name": "member:auth:password-config:put", "Url": "member/api/v1/auth/password-config" }, { "Name": "member:auth:twofactorenabled:post", "Url": "member/api/v1/auth/two-factor" } ] }, { "Name": "member:category", "Scopes": [ { "Name": "member:category:post", "Url": "member/api/admin/v1/category" }, { "Name": "member:category:put", "Url": "member/api/admin/v1/category" }, { "Name": "member:category:delete", "Url": "member/api/admin/v1/category" }, { "Name": "member:category:get-all:get", "Url": "member/api/admin/v1/category/get-all" }, { "Name": "member:category:get", "Url": "member/api/admin/v1/category" }, { "Name": "member:category:assign-client:post", "Url": "member/api/admin/v1/category/assign-client" }, { "Name": "member:category:unassign-client:post", "Url": "member/api/admin/v1/category/unassign-client" }, { "Name": "member:category:get-assign:get", "Url": "member/api/admin/v1/category/get-assign" }, { "Name": "member:category:get-unassign:get", "Url": "member/api/admin/v1/category/get-unassign" } ] }, { "Name": "member:class", "Scopes": [ { "Name": "member:class:get-all-by-parent-client:get", "Url": "member/api/v1/class/get-all-by-parent-client" }, { "Name": "member:class:get-class-assigned-clients:get", "Url": "member/api/v1/class/get-class-assigned-clients" }, { "Name": "member:class:get-class-unassigned-clients:get", "Url": "member/api/v1/class/get-class-unassigned-clients" }, { "Name": "member:class:get-by-class:get", "Url": "member/api/v1/class/get-by-class" }, { "Name": "member:class:add-class:post", "Url": "member/api/v1/class/add-class" }, { "Name": "member:class:edit-class:put", "Url": "member/api/v1/class/edit-class" }, { "Name": "member:class:assign-clients-to-class:put", "Url": "member/api/v1/class/assign-clients-to-class" }, { "Name": "member:class:unassign-clients-from-class:put", "Url": "member/api/v1/class/unassign-clients-from-class" }, { "Name": "member:class:delete-class:delete", "Url": "member/api/v1/class/delete-class" } ] }, { "Name": "member:client", "Scopes": [ { "Name": "member:client:get-providers:get", "Url": "member/api/v1/client/get-providers" }, { "Name": "member:client:get-countries:get", "Url": "member/api/v1/client/get-countries" }, { "Name": "member:client:get-languages:get", "Url": "member/api/v1/client/get-languages" }, { "Name": "member:client:savekycdocument:put", "Url": "member/api/v1/client/save-kyc-document" }, { "Name": "member:client:get", "Url": "member/api/v1/client" }, { "Name": "member:client:get-all:post", "Url": "member/api/admin/v1/client/get-all" }, { "Name": "member:client:get-all:get", "Url": "member/api/admin/v1/client/get-all" }, { "Name": "member:client:export-csv:get", "Url": "member/api/admin/v1/client/export-csv" }, { "Name": "member:client:export-excel:get", "Url": "member/api/admin/v1/client/export-excel" }, { "Name": "member:client:name:get", "Url": "member/api/admin/v1/client/name" }, { "Name": "member:client:get-username:get", "Url": "member/api/admin/v1/client/get-username" }, { "Name": "member:client:send-client-info:get", "Url": "member/api/admin/v1/client/send-client-info" }, { "Name": "member:client:send-email:get", "Url": "member/api/admin/v1/client/send-email" }, { "Name": "member:client:unverified:get", "Url": "member/api/admin/v1/client/unverified" }, { "Name": "member:client:client-parent-info:get", "Url": "member/api/admin/v1/client/client-parent-info" }, { "Name": "member:client:count:get", "Url": "member/api/admin/v1/client/count" }, { "Name": "member:client:post", "Url": "member/api/admin/v1/client" }, { "Name": "member:client:put", "Url": "member/api/admin/v1/client" }, { "Name": "member:client:contact:post", "Url": "member/api/admin/v1/client/contact" }, { "Name": "member:client:providers:post", "Url": "member/api/admin/v1/client/providers" }, { "Name": "member:client:address:post", "Url": "member/api/admin/v1/client/address" }, { "Name": "member:client:config:post", "Url": "member/api/admin/v1/client/config" }, { "Name": "member:client:set-active-status:put", "Url": "member/api/admin/v1/client/set-active-status" }, { "Name": "member:client:delete", "Url": "member/api/admin/v1/client" }, { "Name": "member:client:basic:put", "Url": "member/api/admin/v1/client/basic" }, { "Name": "member:client:contact:put", "Url": "member/api/admin/v1/client/contact" }, { "Name": "member:client:without-login:put", "Url": "member/api/admin/v1/client/without-login" }, { "Name": "member:client:unassign-providers:delete", "Url": "member/api/admin/v1/client/unassign-provider" }, { "Name": "member:client:set-default-providers:put", "Url": "member/api/admin/v1/client/set-default-provider" }, { "Name": "member:client:assign-countries:post", "Url": "member/api/admin/v1/client/assign-countries" }, { "Name": "member:client:unassign-countries:delete", "Url": "member/api/admin/v1/client/unassign-countries" }, { "Name": "member:client:set-default-country:put", "Url": "member/api/admin/v1/client/set-default-country" }, { "Name": "member:client:assign-languages:post", "Url": "member/api/admin/v1/client/assign-languages" }, { "Name": "member:client:unassign-language:delete", "Url": "member/api/admin/v1/client/unassign-language" }, { "Name": "member:client:set-default-language:put", "Url": "member/api/admin/v1/client/set-default-language" }, { "Name": "member:client:get-all-parents:get", "Url": "member/api/admin/v1/client/get-all-parents" }, { "Name": "member:client:get-all-children:get", "Url": "member/api/admin/v1/client/get-all-children" }, { "Name": "member:client:get-config:get", "Url": "member/api/admin/v1/client/get-config" }, { "Name": "member:client:categories:get", "Url": "member/api/admin/v1/client/categories" }, { "Name": "member:client:get-all-lookup:get", "Url": "member/api/admin/v1/client/get-all-lookup" }, { "Name": "member:client:whatsapp-token:post", "Url": "member/api/admin/v1/client/whatsapp-token" }, { "Name": "member:client:whatsapp-token:put", "Url": "member/api/admin/v1/client/whatsapp-token" }, { "Name": "member:client:reject-signup:post", "Url": "member/api/admin/v1/client/reject-signup" }, { "Name": "member:client:approve-signup:post", "Url": "member/api/admin/v1/client/approve-signup" } ] }, { "Name": "member:contact", "Scopes": [ { "Name": "member:contact:post", "Url": "member/api/v1/contact" }, { "Name": "member:contact:get-all:get", "Url": "member/api/v1/contact/get-all" }, { "Name": "member:contact:add-contact:post", "Url": "member/api/v1/contact/add-contact" }, { "Name": "member:contact:get-contacts:get", "Url": "member/api/v1/contact/get-contacts" }, { "Name": "member:contact:delete-contacts:post", "Url": "member/api/v1/contact/delete-contacts" }, { "Name": "member:contact:put", "Url": "member/api/v1/contact/update" } ] }, { "Name": "member:dashboard", "Scopes": [ { "Name": "member:dashboard:provider:get", "Url": "member/api/admin/v1/dashboard/provider" }, { "Name": "member:dashboard:provider-count:get", "Url": "member/api/admin/v1/dashboard/provider-count" }, { "Name": "member:dashboard:client:get", "Url": "member/api/admin/v1/dashboard/client" }, { "Name": "member:dashboard:client-count:get", "Url": "member/api/admin/v1/dashboard/client-count" }, { "Name": "member:dashboard:user-count:get", "Url": "member/api/admin/v1/dashboard/user-count" } ] }, { "Name": "member:group", "Scopes": [ { "Name": "member:group:get-all:get", "Url": "member/api/admin/v1/group/get-all" }, { "Name": "member:group:post", "Url": "member/api/admin/v1/group" }, { "Name": "member:group:role-mappings:post", "Url": "member/api/admin/v1/group/{groupid}/role-mappings" }, { "Name": "member:group:role-mappings:delete", "Url": "member/api/admin/v1/group/{groupid}/role-mappings" }, { "Name": "member:group:get", "Url": "member/api/admin/v1/group/get-group-roles/{groupid}" }, { "Name": "member:group:add-member:post", "Url": "member/api/admin/v1/group/add-member" } ] }, { "Name": "member:login", "Scopes": [ { "Name": "member:login:post", "Url": "member/api/enterprise/v1/login" }, { "Name": "member:login:delete", "Url": "member/api/enterprise/v1/login" }, { "Name": "member:login:post", "Url": "member/api/enterprise/v1/login/add-login" }, { "Name": "member:login:get-details:get", "Url": "member/api/enterprise/v1/login/get-details" }, { "Name": "member:login:post", "Url": "member/api/admin/v1/login" }, { "Name": "member:login:delete", "Url": "member/api/admin/v1/login" }, { "Name": "member:login:post", "Url": "member/api/admin/v1/login/add-login" }, { "Name": "member:login:get-details:get", "Url": "member/api/admin/v1/login/get-details" } ] }, { "Name": "member:loginpreference", "Scopes": [ { "Name": "member:loginpreference:getloginpreferencebykey:get", "Url": "member/api/v1/loginpreference/get-login-preference-by-key" }, { "Name": "member:loginpreference:getallloginpreference:get", "Url": "member/api/v1/loginpreference/get-all-login-preference" }, { "Name": "member:loginpreference:getloginpreferencebytype:get", "Url": "member/api/v1/loginpreference/get-login-preference-by-type" } ] }, { "Name": "member:menu", "Scopes": [ { "Name": "member:menu:get-all:get", "Url": "member/api/admin/v1/menu/get-all" }, { "Name": "member:menu:get", "Url": "member/api/admin/v1/menu" }, { "Name": "member:menu:post", "Url": "member/api/admin/v1/menu" }, { "Name": "member:menu:post", "Url": "member/api/admin/v1/menu/menu-action" }, { "Name": "member:menu:put", "Url": "member/api/admin/v1/menu" }, { "Name": "member:menu:menu-action:put", "Url": "member/api/admin/v1/menu/menu-action" }, { "Name": "member:menu:menu-order:put", "Url": "member/api/admin/v1/menu/menu-order" }, { "Name": "member:menu:delete", "Url": "member/api/admin/v1/menu" }, { "Name": "member:menu:menu-action:delete", "Url": "member/api/admin/v1/menu/menu-action" }, { "Name": "member:menu:get-scopes:get", "Url": "member/api/admin/v1/menu/get-scopes" }, { "Name": "member:menu:assign-menu-action-scope:post", "Url": "member/api/admin/v1/menu/assign-menu-action-scope" } ] }, { "Name": "member:permission", "Scopes": [ { "Name": "member:permission:get-policy-scopes-map:get", "Url": "member/api/admin/v1/permission/get-policy-scopes-map" }, { "Name": "member:permission:get-policy-menu-map:get", "Url": "member/api/admin/v1/permission/get-policy-menu-map" }, { "Name": "member:permission:assign-permission:post", "Url": "member/api/admin/v1/permission/assign-permission" }, { "Name": "member:permission:post", "Url": "member/api/admin/v1/permission" } ] }, { "Name": "member:policy", "Scopes": [ { "Name": "member:policy:get", "Url": "member/api/admin/v1/policy" }, { "Name": "member:policy:delete", "Url": "member/api/admin/v1/policy" }, { "Name": "member:policy:get-all:get", "Url": "member/api/admin/v1/policy/get-all" }, { "Name": "member:policy:get-all-user:get", "Url": "member/api/admin/v1/policy/get-all-user" }, { "Name": "member:policy:post", "Url": "member/api/admin/v1/policy" }, { "Name": "member:policy:category:get", "Url": "member/api/admin/v1/policy/category" } ] }, { "Name": "member:profile", "Scopes": [ { "Name": "member:profile:get-all:get", "Url": "member/api/v1/profile/get-all" }, { "Name": "member:profile:get", "Url": "member/api/v1/profile" }, { "Name": "member:profile:post", "Url": "member/api/v1/profile" }, { "Name": "member:profile:addadancedprofilewithcontact:post", "Url": "member/api/v1/profile/advanced" }, { "Name": "member:profile:editadancedprofilewithcontact:put", "Url": "member/api/v1/profile/advanced" }, { "Name": "member:profile:put", "Url": "member/api/v1/profile" }, { "Name": "member:profile:delete", "Url": "member/api/v1/profile" }, { "Name": "member:profile:assign:post", "Url": "member/api/v1/profile/assign" }, { "Name": "member:profile:unassign:post", "Url": "member/api/v1/profile/unassign" } ] }, { "Name": "member:provider", "Scopes": [ { "Name": "member:get-all-providers-lookup:get", "Url": "member/api/v1/provider/get-all-providers-lookup" }, { "Name": "member:provider:get", "Url": "member/api/v1/provider" }, { "Name": "member:provider:get-all:post", "Url": "member/api/admin/v1/provider/get-all" }, { "Name": "member:provider:export-csv:get", "Url": "member/api/admin/v1/provider/export-csv" }, { "Name": "member:provider:export-excel:get", "Url": "member/api/admin/v1/provider/export-excel" }, { "Name": "member:provider:get", "Url": "member/api/admin/v1/provider" }, { "Name": "member:provider:get", "Url": "member/api/admin/v1/provider/info" }, { "Name": "member:provider:post", "Url": "member/api/admin/v1/provider" }, { "Name": "member:provider:add-without-login:post", "Url": "member/api/admin/v1/provider/add-without-login" }, { "Name": "member:provider:add-default-type-without-login:post", "Url": "member/api/admin/v1/provider/add-default-type-without-login" }, { "Name": "member:provider:add-account-link-to-provider:post", "Url": "member/api/admin/v1/provider/add-account-link-to-provider" }, { "Name": "member:provider:contact:post", "Url": "member/api/admin/v1/provider/contact" }, { "Name": "member:provider:request-join:post", "Url": "member/api/admin/v1/provider/request-join" }, { "Name": "member:provider:address:post", "Url": "member/api/admin/v1/provider/address" }, { "Name": "member:provider:config:post", "Url": "member/api/admin/v1/provider/config" }, { "Name": "member:provider:integration:post", "Url": "member/api/admin/v1/provider/integration" }, { "Name": "member:provider:provider-parent-info:get", "Url": "member/api/admin/v1/provider/provider-parent-info" }, { "Name": "member:provider:supplier-parent-info:get", "Url": "member/api/admin/v1/provider/supplier-parent-info" }, { "Name": "member:provider:bulk:post", "Url": "member/api/admin/v1/provider/bulk" }, { "Name": "member:provider:set-active-status:put", "Url": "member/api/admin/v1/provider/set-active-status" }, { "Name": "member:provider:delete", "Url": "member/api/admin/v1/provider" }, { "Name": "member:provider:contact:put", "Url": "member/api/admin/v1/provider/contact" }, { "Name": "member:provider:no-login:put", "Url": "member/api/admin/v1/provider/no-login" }, { "Name": "member:provider:put", "Url": "member/api/admin/v1/provider" }, { "Name": "member:provider:categories:get", "Url": "member/api/admin/v1/provider/categories" }, { "Name": "member:provider:activate-deactivate-provider:post", "Url": "member/api/admin/v1/provider/activate-deactivate-provider" }, { "Name": "member:get-all-providers-lookup:get", "Url": "member/api/admin/v1/provider/get-all-providers-lookup" }, { "Name": "member:provider:add-provider-without-login-with-info:post", "Url": "member/api/admin/v1/provider/add-provider-without-login-with-info" }, { "Name": "member:update-provider-with-info-with-address:put", "Url": "member/api/admin/v1/provider/update-provider-with-info-with-address" }, { "Name": "member:activate-bulk-provider:patch", "Url": "member/api/admin/v1/provider/activate-bulk-provider" }, { "Name": "member:deactivate-bulk-provider:patch", "Url": "member/api/admin/v1/provider/deactivate-bulk-provider" }, { "Name": "member:assign-language:post", "Url": "member/api/admin/v1/provider/assign-language" }, { "Name": "member:unassign-language:post", "Url": "member/api/admin/v1/provider/unassign-language" }, { "Name": "member:get-all-languages:get", "Url": "member/api/admin/v1/provider/get-all-languages" }, { "Name": "member:get-unassigned-languages:get", "Url": "member/api/admin/v1/provider/get-unassigned-languages" }, { "Name": "member:assign-country:post", "Url": "member/api/admin/v1/provider/assign-country" }, { "Name": "member:unassign-country:post", "Url": "member/api/admin/v1/provider/unassign-country" }, { "Name": "member:get-all-countries:get", "Url": "member/api/admin/v1/provider/get-all-countries" }, { "Name": "member:get-unassigned-countries:get", "Url": "member/api/admin/v1/provider/get-unassigned-countries" }, { "Name": "member:assign-currency:post", "Url": "member/api/admin/v1/provider/assign-currency" }, { "Name": "member:unassign-currency:post", "Url": "member/api/admin/v1/provider/unassign-currency" }, { "Name": "member:get-all-currencies:get", "Url": "member/api/admin/v1/provider/get-all-currencies" }, { "Name": "member:get-unassigned-currencies:get", "Url": "member/api/admin/v1/provider/get-unassigned-currencies" }, { "Name": "member:assign-working-days:post", "Url": "member/api/admin/v1/provider/assign-working-days" }, { "Name": "member:unassign-working-days:post", "Url": "member/api/admin/v1/provider/unassign-working-days" }, { "Name": "member:get-all-working-days:get", "Url": "member/api/admin/v1/provider/get-all-working-days" }, { "Name": "member:get-unassigned-working-days:get", "Url": "member/api/admin/v1/provider/get-unassigned-working-days" }, { "Name": "member:assign-nationality:post", "Url": "member/api/admin/v1/provider/assign-nationality" }, { "Name": "member:unassign-nationality:post", "Url": "member/api/admin/v1/provider/unassign-nationality" }, { "Name": "member:get-all-nationalities:get", "Url": "member/api/admin/v1/provider/get-all-nationalities" }, { "Name": "member:get-unassigned-nationalities:get", "Url": "member/api/admin/v1/provider/get-unassigned-nationalities" } ] }, { "Name": "member:resource", "Scopes": [ { "Name": "member:resource:get", "Url": "member/api/admin/v1/resource" }, { "Name": "member:resource:post", "Url": "member/api/admin/v1/resource" }, { "Name": "member:resource:scopes:post", "Url": "member/api/admin/v1/resource/scopes" }, { "Name": "member:resource:scopes:post:v2", "Url": "member/api/admin/v1/resource/scopes" }, { "Name": "member:resource:delete", "Url": "member/api/admin/v1/resource" }, { "Name": "member:resource:put", "Url": "member/api/admin/v1/resource" } ] }, { "Name": "member:scope", "Scopes": [ { "Name": "member:scope:get", "Url": "member/api/admin/v1/scope" }, { "Name": "member:scope:post", "Url": "member/api/admin/v1/scope" }, { "Name": "member:scope:put", "Url": "member/api/admin/v1/scope" }, { "Name": "member:scope:delete", "Url": "member/api/admin/v1/scope" } ] }, { "Name": "member:user", "Scopes": [ { "Name": "member:user:change-password:post", "Url": "member/api/v1/user/change-password" }, { "Name": "member:user:change-verified-password:post", "Url": "member/api/v1/user/change-verified-password" }, { "Name": "member:user:change-login-status:put", "Url": "member/api/v1/user/change-login-status" }, { "Name": "member:user:get-config:get", "Url": "member/api/v1/user/get-config" }, { "Name": "member:user:get-client-users:get", "Url": "member/api/v1/user/get-client-users" }, { "Name": "member:user:get-countries:get", "Url": "member/api/v1/user/get-countries" }, { "Name": "member:user:assign-role:post", "Url": "member/api/admin/v1/user/assign-role" }, { "Name": "member:user:unassign-role:post", "Url": "member/api/admin/v1/user/unassign-role" }, { "Name": "member:user:get-all:get", "Url": "member/api/admin/v1/user/get-all" }, { "Name": "member:user:get", "Url": "member/api/admin/v1/user" }, { "Name": "member:user:contact:post", "Url": "member/api/admin/v1/user/contact" }, { "Name": "member:user:contact:put", "Url": "member/api/admin/v1/user/contact" }, { "Name": "member:user:attributes:put", "Url": "member/api/admin/v1/user/attributes" }, { "Name": "member:user:set-active-status:put", "Url": "member/api/admin/v1/user/set-active-status" }, { "Name": "member:user:delete", "Url": "member/api/admin/v1/user" }, { "Name": "member:user:get-admin-users:get", "Url": "member/api/admin/v1/user/get-admin-users" }, { "Name": "member:user:assign-countries:post", "Url": "member/api/admin/v1/user/assign-countries" }, { "Name": "member:user:unassign-countries:delete", "Url": "member/api/admin/v1/user/unassign-countries" }, { "Name": "member:user:set-default-country:put", "Url": "member/api/admin/v1/user/set-default-country" } ] }, { "Name": "member:parent:client", "Scopes": [ { "Name": "member:parent:client:getallclients:get", "Url": "member/api/parent/v1/client/get-all" }, { "Name": "member:parent:client:getclientbyid:get", "Url": "member/api/parent/v1/client" }, { "Name": "member:parent:client:sendclientandrelatedinfo:get", "Url": "member/api/parent/v1/client/send-client-info" }, { "Name": "member:parent:client:addclient:post", "Url": "member/api/parent/v1/client" }, { "Name": "member:parent:client:updateclient:put", "Url": "member/api/parent/v1/client" }, { "Name": "member:parent:client:changeclientstatus:put", "Url": "member/api/parent/v1/client/set-active-status" }, { "Name": "member:parent:client:softdeleteclient:delete", "Url": "member/api/parent/v1/client" }, { "Name": "member:parent:client:getconfig:get", "Url": "member/api/parent/v1/client/get-config" }, { "Name": "member:parent:client:approvekycdocument:put", "Url": "member/api/parent/v1/client/approve-kyc-document" }, { "Name": "member:parent:client:setcontent:put", "Url": "member/api/parent/v1/client/set-content" } ] }, { "Name": "member:enterprise:auth", "Scopes": [ { "Name": "member:enterprise:auth:updatepasswordconfig:put", "Url": "member/api/v1/auth/password-config" } ] }, { "Name": "member:enterprise:category", "Scopes": [ { "Name": "member:enterprise:category:post:post", "Url": "member/api/enterprise/v1/category" }, { "Name": "member:enterprise:category:update:put", "Url": "member/api/enterprise/v1/category" }, { "Name": "member:enterprise:category:delete:delete", "Url": "member/api/enterprise/v1/category" }, { "Name": "member:enterprise:category:getallcategories:get", "Url": "member/api/enterprise/v1/category/get-all" }, { "Name": "member:enterprise:category:getbyid:get", "Url": "member/api/enterprise/v1/category" }, { "Name": "member:enterprise:category:assignclient:post", "Url": "member/api/enterprise/v1/category/assign-client" }, { "Name": "member:enterprise:category:unassignclient:post", "Url": "member/api/enterprise/v1/category/unassign-client" }, { "Name": "member:enterprise:category:getassignclient:get", "Url": "member/api/enterprise/v1/category/get-assign" }, { "Name": "member:enterprise:category:getunassignclient:get", "Url": "member/api/enterprise/v1/category/get-unassign" } ] }, { "Name": "member:enterprise:client", "Scopes": [ { "Name": "member:enterprise:client:getallclients:get", "Url": "member/api/enterprise/v1/client/get-all" }, { "Name": "member:enterprise:client:exportcsvallproviders:get", "Url": "member/api/enterprise/v1/client/export-csv" }, { "Name": "member:enterprise:client:exportexcelallproviders:get", "Url": "member/api/enterprise/v1/client/export-excel" }, { "Name": "member:enterprise:client:getallclientsname:get", "Url": "member/api/enterprise/v1/client/name" }, { "Name": "member:enterprise:client:getclientusername:get", "Url": "member/api/enterprise/v1/client/get-username" }, { "Name": "member:enterprise:client:getclientbyid:get", "Url": "member/api/enterprise/v1/client" }, { "Name": "member:enterprise:client:getclientbyidwithserviceflag:get", "Url": "member/api/enterprise/v1/client/id" }, { "Name": "member:enterprise:client:sendclientandrelatedinfo:get", "Url": "member/api/enterprise/v1/client/send-client-info" }, { "Name": "member:enterprise:client:sendemailbyclientguid:get", "Url": "member/api/enterprise/v1/client/send-email" }, { "Name": "member:enterprise:client:getunverifieduserrequest:get", "Url": "member/api/enterprise/v1/client/unverified" }, { "Name": "member:enterprise:client:getclientparentinfo:get", "Url": "member/api/enterprise/v1/client/client-parent-info" }, { "Name": "member:enterprise:client:getclientcountbytag:get", "Url": "member/api/enterprise/v1/client/count" }, { "Name": "member:enterprise:client:addclient:post", "Url": "member/api/enterprise/v1/client" }, { "Name": "member:enterprise:client:updateclient:put", "Url": "member/api/enterprise/v1/client" }, { "Name": "member:enterprise:client:addclientwithcontact:post", "Url": "member/api/enterprise/v1/client/contact" }, { "Name": "member:enterprise:client:changeclientstatus:put", "Url": "member/api/enterprise/v1/client/set-active-status" }, { "Name": "member:enterprise:client:softdeleteclient:delete", "Url": "member/api/enterprise/v1/client" }, { "Name": "member:enterprise:client:updateclientwithcontact:put", "Url": "member/api/enterprise/v1/client/contact" }, { "Name": "member:enterprise:client:getallparents:get", "Url": "member/api/enterprise/v1/client/get-all-parents" }, { "Name": "member:enterprise:client:getconfig:get", "Url": "member/api/enterprise/v1/client/get-config" }, { "Name": "member:enterprise:client:getcategories:get", "Url": "member/api/enterprise/v1/client/categories" }, { "Name": "member:enterprise:client:approvekycdocument:put", "Url": "member/api/enterprise/v1/client/approve-kyc-document" }, { "Name": "member:enterprise:client:setcontent:put", "Url": "member/api/enterprise/v1/client/set-content" }, { "Name": "member:enterprise:client:getallclientslookup:get", "Url": "member/api/enterprise/v1/client/get-all-lookup" }, { "Name": "member:enterprise:client:getallclientsbusinessurl:get", "Url": "member/api/enterprise/v1/client/web-url" }, { "Name": "member:enterprise:client:updateclientsbusinessurl:put", "Url": "member/api/enterprise/v1/client/web-url" } ] }, { "Name": "member:enterprise:dashboard", "Scopes": [ { "Name": "member:enterprise:dashboard:getallprovidersbyaccount:get", "Url": "member/api/enterprise/v1/dashboard/provider" }, { "Name": "member:enterprise:dashboard:getallproviderscount:get", "Url": "member/api/enterprise/v1/dashboard/provider-count" }, { "Name": "member:enterprise:dashboard:getallclientsbyaccount:get", "Url": "member/api/enterprise/v1/dashboard/client" }, { "Name": "member:enterprise:dashboard:getallclientscount:get", "Url": "member/api/enterprise/v1/dashboard/client-count" }, { "Name": "member:enterprise:dashboard:getalluserscount:get", "Url": "member/api/enterprise/v1/dashboard/user-count" } ] }, { "Name": "member:enterprise:event", "Scopes": [ { "Name": "member:enterprise:event:getevents:get", "Url": "member/api/enterprise/v1/event/get-all" } ] }, { "Name": "member:enterprise:group", "Scopes": [ { "Name": "member:enterprise:group:getall:get", "Url": "member/api/enterprise/v1/group/get-all" }, { "Name": "member:enterprise:group:create:post", "Url": "member/api/enterprise/v1/group" }, { "Name": "member:enterprise:group:updategroup:put", "Url": "member/api/enterprise/v1/group/update-group" }, { "Name": "member:enterprise:group:addrolemappings:post", "Url": "member/api/enterprise/v1/group/{groupid}/role-mappings" }, { "Name": "member:enterprise:group:removerolemappings:delete", "Url": "member/api/enterprise/v1/group/{groupid}/role-mappings" }, { "Name": "member:enterprise:group:managegrouproles:post", "Url": "member/api/enterprise/v1/group/manage-group-roles" }, { "Name": "member:enterprise:group:getrolemappings:get", "Url": "member/api/enterprise/v1/group/get-group-roles/{groupid}" }, { "Name": "member:enterprise:group:addmember:post", "Url": "member/api/enterprise/v1/group/add-member" } ] }, { "Name": "member:enterprise:menu", "Scopes": [ { "Name": "member:enterprise:menu:getallmenu:get", "Url": "member/api/enterprise/v1/menu/get-all" }, { "Name": "member:enterprise:menu:getmenubyid:get", "Url": "member/api/enterprise/v1/menu" }, { "Name": "member:enterprise:menu:addmenu:post", "Url": "member/api/enterprise/v1/menu" }, { "Name": "member:enterprise:menu:addmenuactionbymenuid:post", "Url": "member/api/enterprise/v1/menu/menu-action" }, { "Name": "member:enterprise:menu:updatemenu:put", "Url": "member/api/enterprise/v1/menu" }, { "Name": "member:enterprise:menu:updatemenuaction:put", "Url": "member/api/enterprise/v1/menu/menu-action" }, { "Name": "member:enterprise:menu:updatemenuorder:put", "Url": "member/api/enterprise/v1/menu/menu-order" }, { "Name": "member:enterprise:menu:deletemenu:delete", "Url": "member/api/enterprise/v1/menu" }, { "Name": "member:enterprise:menu:deletemenuaction:delete", "Url": "member/api/enterprise/v1/menu/menu-action" }, { "Name": "member:enterprise:menu:getscopes:get", "Url": "member/api/enterprise/v1/menu/get-scopes" }, { "Name": "member:enterprise:menu:assignmenuactionscopes:post", "Url": "member/api/enterprise/v1/menu/assign-menu-action-scope" } ] }, { "Name": "member:enterprise:permission", "Scopes": [ { "Name": "member:enterprise:permission:getauthorizatedscopes:get", "Url": "member/api/enterprise/v1/permission/get-policy-scopes-map" }, { "Name": "member:enterprise:permission:getauthorizatedmenus:get", "Url": "member/api/enterprise/v1/permission/get-policy-menu-map" }, { "Name": "member:enterprise:permission:assignpermission:post", "Url": "member/api/enterprise/v1/permission/assign-permission" }, { "Name": "member:enterprise:permission:assignpermission:post", "Url": "member/api/enterprise/v1/permission" } ] }, { "Name": "member:enterprise:policy", "Scopes": [ { "Name": "member:enterprise:policy:getpolicy:get", "Url": "member/api/enterprise/v1/policy" }, { "Name": "member:enterprise:policy:deletepolicy:delete", "Url": "member/api/enterprise/v1/policy" }, { "Name": "member:enterprise:policy:getpolicies:get", "Url": "member/api/enterprise/v1/policy/get-all" }, { "Name": "member:enterprise:policy:getpolicies:get", "Url": "member/api/enterprise/v1/policy/get-all-user" }, { "Name": "member:enterprise:policy:addpolicyrole:post", "Url": "member/api/enterprise/v1/policy" } ] }, { "Name": "member:enterprise:providercategory", "Scopes": [ { "Name": "member:enterprise:providercategory:post:post", "Url": "member/api/enterprise/v1/providercategory" }, { "Name": "member:enterprise:providercategory:update:put", "Url": "member/api/enterprise/v1/providercategory" }, { "Name": "member:enterprise:providercategory:delete:delete", "Url": "member/api/enterprise/v1/providercategory" }, { "Name": "member:enterprise:providercategory:getallcategories:get", "Url": "member/api/enterprise/v1/providercategory/get-all" }, { "Name": "member:enterprise:providercategory:exportcsvallproviders:get", "Url": "member/api/enterprise/v1/providercategory/export-csv" }, { "Name": "member:enterprise:providercategory:exportexcelallproviders:get", "Url": "member/api/enterprise/v1/providercategory/export-excel" }, { "Name": "member:enterprise:providercategory:getbyid:get", "Url": "member/api/enterprise/v1/providercategory" }, { "Name": "member:enterprise:providercategory:assignprovider:post", "Url": "member/api/enterprise/v1/providercategory/assign-provider" }, { "Name": "member:enterprise:providercategory:unassignprovider:post", "Url": "member/api/enterprise/v1/providercategory/unassign-provider" }, { "Name": "member:enterprise:providercategory:getassignprovider:get", "Url": "member/api/enterprise/v1/providercategory/get-assign" }, { "Name": "member:enterprise:providercategory:getunassignprovider:get", "Url": "member/api/enterprise/v1/providercategory/get-unassign" } ] }, { "Name": "member:enterprise:provider", "Scopes": [ { "Name": "member:enterprise:provider:getallproviders:post", "Url": "member/api/enterprise/v1/provider/get-all" }, { "Name": "member:enterprise:provider:exportcsvallproviders:get", "Url": "member/api/enterprise/v1/provider/export-csv" }, { "Name": "member:enterprise:provider:exportexcelallproviders:get", "Url": "member/api/enterprise/v1/provider/export-excel" }, { "Name": "member:enterprise:provider:getproviderbyid:get", "Url": "member/api/enterprise/v1/provider" }, { "Name": "member:enterprise:provider:getproviderinfobyguid:get", "Url": "member/api/enterprise/v1/provider/info" }, { "Name": "member:enterprise:provider:addprovider:post", "Url": "member/api/enterprise/v1/provider" }, { "Name": "member:enterprise:provider:addproviderwithoutlogin:post", "Url": "member/api/enterprise/v1/provider/add-without-login" }, { "Name": "member:enterprise:provider:adddefaulttypeproviderwithoutlogin:post", "Url": "member/api/enterprise/v1/provider/add-default-type-without-login" }, { "Name": "member:enterprise:provider:addaccountlinktoprovider:post", "Url": "member/api/enterprise/v1/provider/add-account-link-to-provider" }, { "Name": "member:enterprise:provider:addproviderwithcontact:post", "Url": "member/api/enterprise/v1/provider/contact" }, { "Name": "member:enterprise:provider:providerjoinrequest:post", "Url": "member/api/enterprise/v1/provider/request-join" }, { "Name": "member:enterprise:provider:addproviderwithaddress:post", "Url": "member/api/enterprise/v1/provider/address" }, { "Name": "member:enterprise:provider:addproviderwithconfig:post", "Url": "member/api/enterprise/v1/provider/config" }, { "Name": "member:enterprise:provider:addproviderwithintegration:post", "Url": "member/api/enterprise/v1/provider/integration" }, { "Name": "member:enterprise:provider:getproviderparentinfo:get", "Url": "member/api/enterprise/v1/provider/provider-parent-info" }, { "Name": "member:enterprise:provider:getsupplierparentinfo:get", "Url": "member/api/enterprise/v1/provider/supplier-parent-info" }, { "Name": "member:enterprise:provider:addbulkprovider:post", "Url": "member/api/enterprise/v1/provider/bulk" }, { "Name": "member:enterprise:provider:changeclientstatus:put", "Url": "member/api/enterprise/v1/provider/set-active-status" }, { "Name": "member:enterprise:provider:softdeleteclient:delete", "Url": "member/api/enterprise/v1/provider" }, { "Name": "member:enterprise:provider:updateproviderwithcontact:put", "Url": "member/api/enterprise/v1/provider/contact" }, { "Name": "member:enterprise:provider:updateprovidernologin:put", "Url": "member/api/enterprise/v1/provider/no-login" }, { "Name": "member:enterprise:provider:updateprovider:put", "Url": "member/api/enterprise/v1/provider" }, { "Name": "member:enterprise:provider:getcategories:get", "Url": "member/api/enterprise/v1/provider/categories" }, { "Name": "member:enterprise:provider:activatedeactivateprovider:post", "Url": "member/api/enterprise/v1/provider/activate-deactivate-provider" }, { "Name": "member:enterprise:provider:getallproviderslookup:get", "Url": "member/api/enterprise/v1/provider/get-all-providers-lookup" }, { "Name": "member:enterprise:provider:addproviderwithoutloginwithinfoonly:post", "Url": "member/api/enterprise/v1/provider/add-provider-without-login-with-info" }, { "Name": "member:enterprise:provider:updateproviderwithcontact:put", "Url": "member/api/enterprise/v1/provider/update-provider-with-info-with-address" }, { "Name": "member:enterprise:provider:activatebulkproviders:patch", "Url": "member/api/enterprise/v1/provider/activate-bulk-provider" }, { "Name": "member:enterprise:provider:deactivatebulkproviders:patch", "Url": "member/api/enterprise/v1/provider/deactivate-bulk-provider" }, { "Name": "member:enterprise:provider:getproviderbyidwithinfoaddress:get", "Url": "member/api/enterprise/v1/provider/get-provider-by-id-with-info-address" }, { "Name": "member:enterprise:provider:assignproviderlanguages:post", "Url": "member/api/enterprise/v1/provider/assign-language" }, { "Name": "member:enterprise:provider:unassignproviderlanguages:post", "Url": "member/api/enterprise/v1/provider/unassign-language" }, { "Name": "member:enterprise:provider:getallproviderlanguages:get", "Url": "member/api/enterprise/v1/provider/get-all-languages" }, { "Name": "member:enterprise:provider:getunassignedproviderlanguages:get", "Url": "member/api/enterprise/v1/provider/get-unassigned-languages" }, { "Name": "member:enterprise:provider:assignprovidercountries:post", "Url": "member/api/enterprise/v1/provider/assign-country" }, { "Name": "member:enterprise:provider:unassignprovidercountries:post", "Url": "member/api/enterprise/v1/provider/unassign-country" }, { "Name": "member:enterprise:provider:getallprovidercountries:get", "Url": "member/api/enterprise/v1/provider/get-all-countries" }, { "Name": "member:enterprise:provider:getunassignedprovidercountries:get", "Url": "member/api/enterprise/v1/provider/get-unassigned-countries" }, { "Name": "member:enterprise:provider:assignprovidercurrencies:post", "Url": "member/api/enterprise/v1/provider/assign-currency" }, { "Name": "member:enterprise:provider:unassignprovidercurrencies:post", "Url": "member/api/enterprise/v1/provider/unassign-currency" }, { "Name": "member:enterprise:provider:getallprovidercurrencies:get", "Url": "member/api/enterprise/v1/provider/get-all-currencies" }, { "Name": "member:enterprise:provider:getunassignedprovidercurrencies:get", "Url": "member/api/enterprise/v1/provider/get-unassigned-currencies" }, { "Name": "member:enterprise:provider:assignproviderworkingdays:post", "Url": "member/api/enterprise/v1/provider/assign-working-days" }, { "Name": "member:enterprise:provider:unassignproviderworkingdays:post", "Url": "member/api/enterprise/v1/provider/unassign-working-days" }, { "Name": "member:enterprise:provider:getallproviderworkingdays:get", "Url": "member/api/enterprise/v1/provider/get-all-working-days" }, { "Name": "member:enterprise:provider:getunassignedproviderworkingdays:get", "Url": "member/api/enterprise/v1/provider/get-unassigned-working-days" }, { "Name": "member:enterprise:provider:assignprovidernationalities:post", "Url": "member/api/enterprise/v1/provider/assign-nationality" }, { "Name": "member:enterprise:provider:unassignprovidernationalities:post", "Url": "member/api/enterprise/v1/provider/unassign-nationality" }, { "Name": "member:enterprise:provider:getallprovidernationalities:get", "Url": "member/api/enterprise/v1/provider/get-all-nationalities" }, { "Name": "member:enterprise:provider:getunassignedprovidernationalities:get", "Url": "member/api/enterprise/v1/provider/get-unassigned-nationalities" } ] }, { "Name": "member:enterprise:resource", "Scopes": [ { "Name": "member:enterprise:resource:getresource:get", "Url": "member/api/enterprise/v1/resource" }, { "Name": "member:enterprise:resource:createresource:post", "Url": "member/api/enterprise/v1/resource" }, { "Name": "member:enterprise:resource:createresourcewithscopes:post", "Url": "member/api/enterprise/v1/resource/scopes" }, { "Name": "member:enterprise:resource:createresourcewithscopesv2:post", "Url": "member/api/enterprise/v1/resource/scopes" }, { "Name": "member:enterprise:resource:deleteresource:delete", "Url": "member/api/enterprise/v1/resource" }, { "Name": "member:enterprise:resource:updateresource:put", "Url": "member/api/enterprise/v1/resource" }, { "Name": "member:enterprise:resource:syncresourcewithscopes:post", "Url": "member/api/enterprise/v1/resource/sync-scopes" } ] }, { "Name": "member:enterprise:scope", "Scopes": [ { "Name": "member:enterprise:scope:getscope:get", "Url": "member/api/enterprise/v1/scope" }, { "Name": "member:enterprise:scope:createscope:post", "Url": "member/api/enterprise/v1/scope" }, { "Name": "member:enterprise:scope:editscope:put", "Url": "member/api/enterprise/v1/scope" }, { "Name": "member:enterprise:scope:deletescope:delete", "Url": "member/api/enterprise/v1/scope" } ] }, { "Name": "member:enterprise:user", "Scopes": [ { "Name": "member:enterprise:user:assignrole:post", "Url": "member/api/enterprise/v1/user/assign-role" }, { "Name": "member:enterprise:user:unassignrole:post", "Url": "member/api/enterprise/v1/user/unassign-role" }, { "Name": "member:enterprise:user:getallusers:get", "Url": "member/api/enterprise/v1/user/get-all" }, { "Name": "member:enterprise:user:getuserbyid:get", "Url": "member/api/enterprise/v1/user" }, { "Name": "member:enterprise:user:adduserwithcontact:post", "Url": "member/api/enterprise/v1/user/contact" }, { "Name": "member:enterprise:user:updateuserwithcontact:put", "Url": "member/api/enterprise/v1/user/contact" }, { "Name": "member:enterprise:user:updateuserattributes:put", "Url": "member/api/enterprise/v1/user/attributes" }, { "Name": "member:enterprise:user:changeuserstatus:put", "Url": "member/api/enterprise/v1/user/set-active-status" }, { "Name": "member:enterprise:user:softdeleteuser:delete", "Url": "member/api/enterprise/v1/user" }, { "Name": "member:enterprise:user:getadmin:get", "Url": "member/api/enterprise/v1/user/get-admin-users" }, { "Name": "member:enterprise:user:assignusercountry:post", "Url": "member/api/enterprise/v1/user/assign-countries" }, { "Name": "member:enterprise:user:unassignusercountry:delete", "Url": "member/api/enterprise/v1/user/unassign-countries" }, { "Name": "member:enterprise:user:setdefaultusercountry:put", "Url": "member/api/enterprise/v1/user/set-default-country" } ] }, { "Name": "member:client:client", "Scopes": [ { "Name": "member:client:client:getclientbyid:get", "Url": "member/api/client/v1/client" }, { "Name": "member:client:client:updateclient:put", "Url": "member/api/client/v1/client" }, { "Name": "member:client:client:approvekycdocument:put", "Url": "member/api/client/v1/client/approve-kyc-document" }, { "Name": "member:client:client:setcontent:put", "Url": "member/api/client/v1/client/set-content" }, { "Name": "member:client:client:getconfig:get", "Url": "member/api/client/v1/client/get-config" } ] }, { "Name": "member:client:logindevice", "Scopes": [ { "Name": "member:client:logindevice:getall:get", "Url": "member/api/client/v1/logindevice" }, { "Name": "member:client:logindevice:showlocation:get", "Url": "member/api/client/v1/logindevice/location" }, { "Name": "member:client:logindevice:settrusted:put", "Url": "member/api/client/v1/logindevice/set_trusted" }, { "Name": "member:client:logindevice:blockaccess:put", "Url": "member/api/client/v1/logindevice/block_access" } ] }, { "Name": "member:client:user", "Scopes": [ { "Name": "member:client:user:adduser:post", "Url": "member/api/client/v1/user/add-user" }, { "Name": "member:client:user:getclient:get", "Url": "member/api/client/v1/user/get-client-users" }, { "Name": "member:client:user:getclientuserbyid:get", "Url": "member/api/client/v1/user" }, { "Name": "member:client:user:resendverificationemail:post", "Url": "member/api/client/v1/user/resend-email" }, { "Name": "member:client:user:updateuseragent:put", "Url": "member/api/client/v1/user/update-user-agent" }, { "Name": "member:client:user:softdeleteagent:delete", "Url": "member/api/client/v1/user/delete-agent" }, { "Name": "member:client:user:requestemailresetpassword:post", "Url": "member/api/client/v1/user/request-email-reset-password" } ] }, { "Name": "member:admin:client", "Scopes": [ { "Name": "member:admin:client:getallclientsbyparent:get", "Url": "member/api/admin/v1/client/get-all-by-parent" }, { "Name": "member:admin:client:assignclientprovider:post", "Url": "member/api/admin/v1/client/assign-providers" }, { "Name": "member:admin:client:approvekycdocument:put", "Url": "member/api/admin/v1/client/approve-kyc-document" }, { "Name": "member:admin:client:setcontent:put", "Url": "member/api/admin/v1/client/set-content" } ] }, { "Name": "member:event", "Scopes": [ { "Name": "member:event:get-all:get", "Url": "member/api/admin/v1/event/get-all" } ] }, { "Name": "member:admin:group", "Scopes": [ { "Name": "member:admin:group:updategroup:put", "Url": "member/api/admin/v1/group/update-group" }, { "Name": "member:admin:group:managegrouproles:post", "Url": "member/api/admin/v1/group/manage-group-roles" } ] }, { "Name": "member:admin:login", "Scopes": [ { "Name": "member:admin:login:getwatchlist:get", "Url": "member/api/admin/v1/login/watch-list" }, { "Name": "member:admin:login:deletewatchlist:delete", "Url": "member/api/admin/v1/login/watch-list" } ] }, { "Name": "member:admin:loginpreference", "Scopes": [ { "Name": "member:admin:loginpreference:applyloginpreference:post", "Url": "member/api/admin/v1/loginpreference/apply-login-preference" }, { "Name": "member:admin:loginpreference:deleteloginpreference:delete", "Url": "member/api/admin/v1/loginpreference/delete-login-preference" } ] }, { "Name": "member:admin:menu", "Scopes": [ { "Name": "member:admin:menu:getallusermenus:get", "Url": "member/api/admin/v1/menu/get-user-menu" }, { "Name": "member:admin:menu:getmenus:get", "Url": "member/api/admin/v1/menu/get-menu" }, { "Name": "member:admin:menu:getmenusmap:get", "Url": "member/api/admin/v1/menu/get-menu-map" } ] }, { "Name": "member:providercategory", "Scopes": [ { "Name": "member:providercategory:post", "Url": "member/api/admin/v1/providercategory" }, { "Name": "member:providercategory:put", "Url": "member/api/admin/v1/providercategory" }, { "Name": "member:providercategory:delete", "Url": "member/api/admin/v1/providercategory" }, { "Name": "member:providercategory:get-all:get", "Url": "member/api/admin/v1/providercategory/get-all" }, { "Name": "member:providercategory:export-csv:get", "Url": "member/api/admin/v1/providercategory/export-csv" }, { "Name": "member:providercategory:export-excel:get", "Url": "member/api/admin/v1/providercategory/export-excel" }, { "Name": "member:providercategory:get", "Url": "member/api/admin/v1/providercategory" }, { "Name": "member:providercategory:assign-Provider:post", "Url": "member/api/admin/v1/providercategory/assign-provider" }, { "Name": "member:providercategory:unassign-Provider:post", "Url": "member/api/admin/v1/providercategory/unassign-provider" }, { "Name": "member:providercategory:get-assign:get", "Url": "member/api/admin/v1/providercategory/get-assign" }, { "Name": "member:providercategory:get-unassign:get", "Url": "member/api/admin/v1/providercategory/get-unassign" } ] }, { "Name": "member:admin:provider", "Scopes": [ { "Name": "member:admin:provider:addproviderwithoutloginwithinfowithprofile:post", "Url": "member/api/admin/v1/provider/add-provider-without-login-with-info-with-profile" }, { "Name": "member:admin:provider:getproviderbyidwithinfoaddress:get", "Url": "member/api/admin/v1/provider/get-provider-by-id-with-info-address" } ] }, { "Name": "member:admin:resource", "Scopes": [ { "Name": "member:admin:resource:syncresourcewithscopes:post", "Url": "member/api/admin/v1/resource/sync-scopes" }, { "Name": "member:admin:resource:syncresourcewithscopesidentity:post", "Url": "member/api/admin/v1/resource/sync-scopes-identity" } ] }, { "Name": "member:admin:role", "Scopes": [ { "Name": "member:admin:role:getallrolesbyuserorclient:get", "Url": "member/api/admin/v1/role/get-roles-by-user-client" }, { "Name": "member:admin:role:getallroleswithfilters:get", "Url": "member/api/admin/v1/role/get-all" }, { "Name": "member:admin:role:deletepolicyrole:delete", "Url": "member/api/admin/v1/role" }, { "Name": "member:admin:role:addrole:post", "Url": "member/api/admin/v1/role" }, { "Name": "member:admin:role:updaterole:put", "Url": "member/api/admin/v1/role" }, { "Name": "member:admin:role:assignmenu:post", "Url": "member/api/admin/v1/role/assign-menu" }, { "Name": "member:admin:role:assignmenubulk:post", "Url": "member/api/admin/v1/role/assign-menu-bulk" }, { "Name": "member:admin:role:unassignmenu:post", "Url": "member/api/admin/v1/role/unassign-menu" }, { "Name": "member:admin:role:assignendpoint:post", "Url": "member/api/admin/v1/role/assign-endpoint" } ] }, { "Name": "member:admin:scope", "Scopes": [ { "Name": "member:admin:scope:getallendpoints:get", "Url": "member/api/admin/v1/scope/get-all-endpoints" }, { "Name": "member:admin:scope:getallendpointsbyrole:get", "Url": "member/api/admin/v1/scope/get-all-endpoints-by-role" } ] }, { "Name": "member:admin:user", "Scopes": [ { "Name": "member:admin:user:getusergroups:get", "Url": "member/api/admin/v1/user/get-user-groups/{userguid}" }, { "Name": "member:admin:user:addusertogroup:post", "Url": "member/api/admin/v1/user/add-user-group" }, { "Name": "member:admin:user:removeuserfromgroup:delete", "Url": "member/api/admin/v1/user/remove-user-group/{userguid}/{groupid}" }, { "Name": "member:admin:user:getusersbyproviderlookup:get", "Url": "member/api/admin/v1/user/get-users-provider-lookup" }, { "Name": "member:admin:user:getusersbyrole:get", "Url": "member/api/admin/v1/user/get-users-by-role" }, { "Name": "member:admin:user:getalluserslookup:get", "Url": "member/api/admin/v1/user/get-all-users-lookup" }, { "Name": "member:admin:user:adduserwithcontactbasic:post", "Url": "member/api/admin/v1/user/contact-basic" }, { "Name": "member:admin:user:adduserwithcontactwithdefaultpassword:post", "Url": "member/api/admin/v1/user/contact-default-password" }, { "Name": "member:admin:user:addclientstouser:post", "Url": "member/api/admin/v1/user/add-clients" }, { "Name": "member:admin:user:addproviderstouser:post", "Url": "member/api/admin/v1/user/add-providers" }, { "Name": "member:admin:user:removeclientsfromuser:post", "Url": "member/api/admin/v1/user/remove-clients" }, { "Name": "member:admin:user:removeprovidersfromuser:post", "Url": "member/api/admin/v1/user/remove-providers" }, { "Name": "member:admin:user:resetpassword:post", "Url": "member/api/admin/v1/user/custom-reset-password" }, { "Name": "member:admin:user:requestresetpasswordbyphonenumber:post", "Url": "member/api/admin/v1/user/request-reset-password-phone-number" }, { "Name": "member:admin:user:requestresendotp:post", "Url": "member/api/admin/v1/user/request-resend-otp" }, { "Name": "member:admin:user:toggleuseractivationstatus:post", "Url": "member/api/admin/v1/user/toggle-user-activation" } ] }, { "Name": "member:system:cache", "Scopes": [ { "Name": "member:system:cache:cachereload:get", "Url": "member/api/system/v1/cache/reload" }, { "Name": "member:system:cache:cachestatus:get", "Url": "member/api/system/v1/cache/status" }, { "Name": "member:system:cache:cachestatus:get1", "Url": "member/api/system/v1/cache/status" } ] } ]',
	(select id from infrastructure.service where tag ='MEMBER' ),true,false,true,null 
where not exists (select 1 from member.service_scope where tag = 'MEMBER');




 INSERT INTO "member"."scope" (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scope_name,resource_name,url,service_id)
 select uuid_generate_v4(),true,false,now(),2,NULL,NULL,null,null,'member:admin:permission:assignscopestorole:post','member:admin:permission','member/api/admin/v1/permission/assign-scopes-role',(select id from infrastructure.service s  where tag ='MEMBER') 
 where not exists (select 1 from "member"."scope" where scope_name = 'member:admin:permission:assignscopestorole:post');

 INSERT INTO "member"."scope" (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scope_name,resource_name,url,service_id)
 select uuid_generate_v4(),true,false,now(),2,NULL,NULL,null,null,'member:admin:permission:unassignscopesfromrole:post','member:admin:permission','member/api/admin/v1/permission/unassign-scopes-role',(select id from infrastructure.service s  where tag ='MEMBER')
where not exists (select 1 from "member"."scope" where scope_name = 'member:admin:permission:unassignscopesfromrole:post' );

 INSERT INTO "member"."scope" (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scope_name,resource_name,url,service_id)
 select uuid_generate_v4(),true,false,now(),2,NULL,NULL,null,null,'member:admin:permission:getassignedscopesrole:get','member:admin:permission','member/api/admin/v1/permission/get-assigned-scopes-role',(select id from infrastructure.service s  where tag ='MEMBER')
where not exists (select 1 from "member"."scope" where scope_name = 'member:admin:permission:getassignedscopesrole:get' );

 INSERT INTO "member"."scope" (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scope_name,resource_name,url,service_id)
 select uuid_generate_v4(),true,false,now(),2,NULL,NULL,null,null,'member:admin:permission:getunassignedscopesrole:get','member:admin:permission','member/api/admin/v1/permission/get-unassigned-scopes-role',(select id from infrastructure.service s  where tag ='MEMBER')
where not exists (select 1 from "member"."scope" where scope_name = 'member:admin:permission:getunassignedscopesrole:get' );





CREATE OR REPLACE FUNCTION member.ufn_v1_scopes_in_role_count(p_role_tag text, p_scope_url text, p_tenant_id bigint)
 RETURNS integer
 LANGUAGE plpgsql
AS $function$
DECLARE
  v_count integer;
BEGIN
select COUNT(*) INTO v_count
	 from "member".scope s
	 where s.id in (select scope_id from "member".scope_role sr  
	 join "member"."role" r on r.id = sr.role_id
	 where r.tag = p_role_tag
	 and r.tenant_id = p_tenant_id 
	 and r.is_active = true 
	 and r.is_deleted = false)
	 and s.is_active = true 
	 and s.is_deleted = false
     and (s.scope_name ilike '%' || p_scope_url || '%' or s.url ilike '%' || p_scope_url || '%' or p_scope_url is null);
  RETURN v_count;
END;
$function$
;



CREATE OR REPLACE FUNCTION member.ufn_v1_scopes_not_in_role_count(p_role_tag text, p_scope_url text, p_tenant_id bigint)
 RETURNS integer
 LANGUAGE plpgsql
AS $function$
DECLARE
  v_count integer;
BEGIN
select COUNT(*) INTO v_count 
	 from "member".scope s
	 where s.id not in (select scope_id from "member".scope_role sr  
	 join "member"."role" r on r.id = sr.role_id
	 where r.tag = p_role_tag
	 and r.tenant_id = p_tenant_id 
	 and r.is_active = true 
	 and r.is_deleted = false)
	 and s.is_active = true 
	 and s.is_deleted = false
     and (s.scope_name ilike '%' || p_scope_url || '%' or s.url ilike '%' || p_scope_url || '%' or p_scope_url is null);
  RETURN v_count;
END;
$function$
;




CREATE OR REPLACE FUNCTION member.ufn_v1_scopes_not_in_role_get(p_role_tag text, p_scope_url text, p_tenant_id bigint, p_page_size integer, p_page_number integer)
 RETURNS TABLE(record_guid uuid, scope_name text, url character varying)
 LANGUAGE plpgsql
AS $function$
begin

  RETURN QUERY
	   select 
		 s.record_guid,
		 s.scope_name,
		 s.url 
	 from "member".scope s
	 where s.id not in (select scope_id from "member".scope_role sr  
	 join "member"."role" r on r.id = sr.role_id
	 where r.tag = p_role_tag
	 and r.tenant_id = p_tenant_id 
	 and r.is_active = true 
	 and r.is_deleted = false)
	 and s.is_active = true 
	 and s.is_deleted = false
     and (s.scope_name ilike '%' || p_scope_url || '%' or s.url ilike '%' || p_scope_url || '%' or p_scope_url is null)
	      order by s.id desc
      LIMIT p_page_size 
    OFFSET (p_page_number - 1) * p_page_size ;
END;
$function$
;



CREATE OR REPLACE FUNCTION member.ufn_v1_scopes_in_role_count(p_role_tag text, p_scope_url text, p_tenant_id bigint)
 RETURNS integer
 LANGUAGE plpgsql
AS $function$
DECLARE
  v_count integer;
BEGIN
select COUNT(*) INTO v_count
	 from "member".scope s
	 where s.id in (select scope_id from "member".scope_role sr  
	 join "member"."role" r on r.id = sr.role_id
	 where r.tag = p_role_tag
	 and r.tenant_id = p_tenant_id 
	 and r.is_active = true 
	 and r.is_deleted = false)
	 and s.is_active = true 
	 and s.is_deleted = false
     and (s.scope_name ilike '%' || p_scope_url || '%' or s.url ilike '%' || p_scope_url || '%' or p_scope_url is null);
  RETURN v_count;
END;
$function$
;




CREATE OR REPLACE FUNCTION member.ufn_v1_scopes_in_role_get(p_role_tag text, p_scope_url text, p_tenant_id bigint, p_page_size integer, p_page_number integer)
 RETURNS TABLE(record_guid uuid, scope_name text, url character varying)
 LANGUAGE plpgsql
AS $function$
begin

  RETURN QUERY
  select 
		 s.record_guid,
		 s.scope_name,
		 s.url 
	 from "member".scope s
	 where s.id in (select scope_id from "member".scope_role sr  
	 join "member"."role" r on r.id = sr.role_id
	 where r.tag = p_role_tag
	 and r.tenant_id = p_tenant_id 
	 and r.is_active = true 
	 and r.is_deleted = false)
	 and s.is_active = true 
	 and s.is_deleted = false
     and (s.scope_name ilike '%' || p_scope_url || '%' or s.url ilike '%' || p_scope_url || '%' or p_scope_url is null)
	      order by s.id desc
      LIMIT p_page_size 
    OFFSET (p_page_number - 1) * p_page_size ;
END;
$function$
;


INSERT INTO "configuration".global_configuration 
("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,is_template,service_id)
select 'System_User','2',true,false,NULL,NULL,NULL,false,NULL,NULL,NULL,NULL,3,uuid_generate_v4(),2,now(),NULL,NULL,NULL,NULL,NULL,NULL,false,null
where not exists (select 1 from "configuration".global_configuration where key = 'System_User' and value = '2'); 





CREATE OR REPLACE FUNCTION member.ufn_v1_scope_role_by_names_bulk_delete(_scope_names text[], _role_tag text, _tenant_id bigint)
 RETURNS boolean
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_role_id INTEGER;
    scope_ids_arr int8[];
begin
	
    -- Retrieve the role_id from the role_tag
    SELECT id INTO v_role_id
    FROM "member".role
    WHERE tag = _role_tag 
      AND tenant_id = _tenant_id 
      AND is_deleted = false 
      AND is_active = true;

    -- Raise an exception if the role_id is not found
    IF v_role_id IS NULL THEN
        RAISE EXCEPTION 'Role with tag % not found', _role_tag
        USING ERRCODE = 'P0001';  -- ERRCODE for user-defined exceptions
    END IF;
    
    -- Retrieve the scope_ids based on record_guids
    SELECT array_agg(id) INTO scope_ids_arr
    FROM "member".scope s
    WHERE s.scope_name = ANY(_scope_names);

    -- Raise an exception if no matching scopes are found
    IF array_length(scope_ids_arr, 1) IS NULL THEN
        RAISE EXCEPTION 'No matching scopes found for provided scope IDs';
    END IF;


    -- Insert the data, ignoring conflicts
    delete from "member".scope_role dsr where dsr.scope_id = ANY (scope_ids_arr) and dsr.role_id = v_role_id;
    
    RETURN true;

END;
$function$
;


CREATE OR REPLACE FUNCTION member.ufn_v1_scope_role_by_names_bulk_add(_scope_names text[], _role_tag text, _tenant_id bigint)
 RETURNS boolean
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_role_id INTEGER;
    scope_ids_arr int8[];
begin
	
    -- Retrieve the role_id from the role_tag
    SELECT id INTO v_role_id
    FROM "member".role
    WHERE tag = _role_tag 
      AND tenant_id = _tenant_id 
      AND is_deleted = false 
      AND is_active = true;

    -- Raise an exception if the role_id is not found
    IF v_role_id IS NULL THEN
        RAISE EXCEPTION 'Role with tag % not found', _role_tag
        USING ERRCODE = 'P0001';  -- ERRCODE for user-defined exceptions
    END IF;
    
    -- Retrieve the scope_ids based on record_guids
    SELECT array_agg(id) INTO scope_ids_arr
    FROM "member".scope s
    WHERE s.scope_name = ANY(_scope_names);

    -- Raise an exception if no matching scopes are found
    IF array_length(scope_ids_arr, 1) IS NULL THEN
        RAISE EXCEPTION 'No matching scopes found for provided scope IDs';
    END IF;


    -- Insert the data, ignoring conflicts
    INSERT INTO "member".scope_role (scope_id, role_id)
    SELECT unnest(scope_ids_arr) AS scope_id, v_role_id
    ON CONFLICT (scope_id, role_id) DO NOTHING;
    
    RETURN true;

END;
$function$
;





   
DO $$
BEGIN
    -- Add column if not exists
    ALTER TABLE "transaction".transaction_payment 
        ADD COLUMN IF NOT EXISTS destination_tenant_account_id BIGINT;

    ALTER TABLE "transaction".transaction_payment 
        ADD COLUMN IF NOT EXISTS destination_client_account_id BIGINT;

    -- Add FK to tenant_account if not exists
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'fk_destination_tenant_account'
    ) THEN
        ALTER TABLE "transaction".transaction_payment 
        ADD CONSTRAINT fk_destination_tenant_account
        FOREIGN KEY (destination_tenant_account_id)
        REFERENCES billing.tenant_account(id);
    END IF;

    -- Add FK to client_account if not exists
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'fk_destination_client_account'
    ) THEN
        ALTER TABLE "transaction".transaction_payment 
        ADD CONSTRAINT fk_destination_client_account
        FOREIGN KEY (destination_client_account_id)
        REFERENCES billing.client_account(id);
    END IF;
END $$;




    INSERT INTO infrastructure.service (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,server_id,"name",description)
    select uuid_generate_v4(),true,false,now(),2,'API_KEY',NULL,NULL,NULL,3,'API_KEY',null
    where not exists (select 1 from infrastructure.service where tag = 'API_KEY');
   
    INSERT INTO infrastructure.service (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,server_id,"name",description)
    select uuid_generate_v4(),true,false,now(),2,'BILLING',NULL,null,null,3,'BILLING',' '
    where not exists (select 1 from infrastructure.service where tag = 'BILLING');
   
   INSERT INTO infrastructure.service (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,server_id,"name",description)
    select uuid_generate_v4(),true,false,now(),2,'CATALOG',NULL,null,null,3,'CATALOG',' '
    where not exists (select 1 from infrastructure.service where tag = 'CATALOG');
   
   
   INSERT INTO infrastructure.service (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,server_id,"name",description)
    select uuid_generate_v4(),true,false,now(),2,'CONFIGURATION',NULL,NULL,NULL,3,'CONFIGURATION',NULL
    where not exists (select 1 from infrastructure.service where tag = 'CONFIGURATION');
   
   INSERT INTO infrastructure.service (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,server_id,"name",description)
    select uuid_generate_v4(),true,false,now(),2,'INFRASTRUCTURE',NULL,NULL,NULL,3,'INFRASTRUCTURE',' '
    where not exists (select 1 from infrastructure.service where tag = 'INFRASTRUCTURE');
   
   INSERT INTO infrastructure.service (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,server_id,"name",description)
    select uuid_generate_v4(),true,false,now(),2,'TRANSACTION',NULL,null,null,3,'TRANSACTION',' '
    where not exists (select 1 from infrastructure.service where tag = 'TRANSACTION');
	
	
	
INSERT INTO "member".service_scope (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scopes,service_id,bypass_authorization,last_sync_realms,new_updates_available,is_auto_sync,last_sync_date) 
select uuid_generate_v4(),true,false,now(),2,'INFRASTRUCTURE',NULL,null,NULL,'',(select id from infrastructure.service where tag = 'INFRASTRUCTURE'),false,null,false,true,null
where not exists (select 1 from "member".service_scope where tag = 'INFRASTRUCTURE');

INSERT INTO "member".service_scope (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scopes,service_id,bypass_authorization,last_sync_realms,new_updates_available,is_auto_sync,last_sync_date) 
select uuid_generate_v4(),true,false,now(),2,'CATALOG',NULL,null,NULL,'',(select id from infrastructure.service where tag = 'CATALOG'),false,null,false,true,null
where not exists (select 1 from "member".service_scope where tag = 'CATALOG');


INSERT INTO "member".service_scope (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scopes,service_id,bypass_authorization,last_sync_realms,new_updates_available,is_auto_sync,last_sync_date) 
select uuid_generate_v4(),true,false,now(),2,'CONFIGURATION',NULL,null,NULL,'',(select id from infrastructure.service where tag = 'CONFIGURATION'),false,null,false,true,null
where not exists (select 1 from "member".service_scope where tag = 'CONFIGURATION');


INSERT INTO "member".service_scope (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scopes,service_id,bypass_authorization,last_sync_realms,new_updates_available,is_auto_sync,last_sync_date) 
select uuid_generate_v4(),true,false,now(),2,'BILLING',NULL,null,NULL,'',(select id from infrastructure.service where tag = 'BILLING'),false,null,false,true,null
where not exists (select 1 from "member".service_scope where tag = 'BILLING');


INSERT INTO "member".service_scope (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scopes,service_id,bypass_authorization,last_sync_realms,new_updates_available,is_auto_sync,last_sync_date) 
select uuid_generate_v4(),true,false,now(),2,'TRANSACTION',NULL,null,NULL,'',(select id from infrastructure.service where tag = 'TRANSACTION'),false,null,false,true,null
where not exists (select 1 from "member".service_scope where tag = 'TRANSACTION');

INSERT INTO "member".service_scope (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,scopes,service_id,bypass_authorization,last_sync_realms,new_updates_available,is_auto_sync,last_sync_date) 
select uuid_generate_v4(),true,false,now(),2,'API_KEY',NULL,null,NULL,'',(select id from infrastructure.service where tag = 'API_KEY'),false,null,false,true,null
where not exists (select 1 from "member".service_scope where tag = 'API_KEY');


alter table "catalog".item_info add column if not exists day_marker int;
alter table "catalog".item_info add column if not exists month_marker int;
alter table "catalog".item_info add column if not exists current_day_count int;
alter table "catalog".item_info add column if not exists current_month_count int;
alter table "catalog".item_info add column if not exists current_day_amount numeric;
alter table "catalog".item_info add column if not exists current_month_amount numeric;




INSERT INTO "catalog".item_details
( item_id, "name", description, language_id, created_date, created_by, alt, "path", media_name, thumbnail_media_path, thumbnail_media_name, link, redirection)
select (select id from "catalog".item i  where tag ='JVQRTS234'), 'Main Loan', 'Main Loan', (select id from "configuration"."language" where code  = 'en'),
now(), 2, '', '', '', '', '', '', ''
where not exists (select 1 from "catalog".item_details 
where item_id=(select id from "catalog".item i  where tag ='JVQRTS234') and language_id = (select id from "configuration"."language" where code  = 'en'));




INSERT INTO configuration.currency (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",symbol,country_id,currency_enum,code,is_default,decimal_places,"number")
select uuid_generate_v4(),true,false,now(),2,'WEST_AFRICAN_CFA_FRANC',NULL,NULL,NULL,'West African CFA franc','CFA',NULL,153,'XOF',false,NULL,952
where not exists (select 1 from configuration.currency where  tag = 'WEST_AFRICAN_CFA_FRANC');



INSERT INTO configuration.currency (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,"name",symbol,country_id,currency_enum,code,is_default,decimal_places,"number")
select uuid_generate_v4(),true,false,now(),2,'CENTRAL_AFRICAN_CFA_FRANC',NULL,NULL,NULL,'Central African CFA franc','FCFA',null,151,'XAF',false,NULL,950
where not exists (select 1 from configuration.currency where  tag = 'CENTRAL_AFRICAN_CFA_FRANC');


INSERT INTO "configuration".criteria_type (id,"name",description,created_by,is_active,is_deleted,tag,record_guid,created_date,parent_id,last_update_date,last_update_by,is_editable)
select 113,'api',NULL,2,true,false,'API',uuid_generate_v4(),now(),NULL,NULL,NULL,true
where not exists (select 1 from "configuration".criteria_type  where id =113);

INSERT INTO "configuration".criteria_category 
(id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description) 
select 11301,'api type',2,113,true,false,false,uuid_generate_v4(),now(),'API_TYPE',NULL,NULL,NULL,NULL,null
where not exists (select 1 from "configuration".criteria_category  where id=11301);

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 11301,311301001,'get',true,false,false,3,uuid_generate_v4(),2,now(),'GET',NULL,NULL,NULL,true,null,null
where not exists (select 1 from "configuration".criteria where id = 311301001);

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 11301,311301002,'post',true,false,false,3,uuid_generate_v4(),2,now(),'POST',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where id=311301002);

INSERT INTO "configuration".criteria (criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 11301,311301003,'put',true,false,false,3,uuid_generate_v4(),2,now(),'PUT',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where id=311301003);
 
INSERT INTO "configuration".criteria_type 
(id,"name",description,created_by,is_active,is_deleted,tag,record_guid,created_date,parent_id,last_update_date,last_update_by,is_editable) 
select 104,'integration','integration',2,true,false,'INTEGRATION',uuid_generate_v4(),now(),NULL,null,null,true
where not exists (select 1 from "configuration".criteria_type  where tag ='INTEGRATION');
	
INSERT INTO "configuration".criteria_category 
(id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description) 
select 112,'endpoint method type',2,104,true,false,false,uuid_generate_v4(),now(),'ENDPOINT_METHOD_TYPE',NULL,NULL,NULL,NULL,NULL 
where not exists (select 1 from "configuration".criteria_category where tag ='ENDPOINT_METHOD_TYPE');


INSERT INTO "configuration".criteria 
(criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 112,3112001,'get',true,false,false,3,uuid_generate_v4(),2,now(),'GET',NULL,NULL,NULL,true,null,null
where not exists (select 1 from "configuration".criteria where id=3112001);

INSERT INTO "configuration".criteria 
(criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 112,3112002,'delete',true,false,false,3,uuid_generate_v4(),2,now(),'DELETE',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where id=3112002);

INSERT INTO "configuration".criteria 
(criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description)
select 112,3112003,'post',true,false,false,3,uuid_generate_v4(),2,now(),'POST',NULL,NULL,NULL,true,null,NULL
where not exists (select 1 from "configuration".criteria where id=3112003);


INSERT INTO "configuration".criteria 
(criteria_category_id,id,"name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 12301,312301001,'Access Key',true,false,false,3,uuid_generate_v4(),2,now(),'ACCESS_KEY',NULL,NULL,NULL,true,null,null
where not exists (select 1 from "configuration".criteria  where tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon') and tag ='ACCESS_KEY');


INSERT INTO "configuration".global_configuration 
("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,is_template,service_id)
select 'API_KEY_SECRET','ZW4YeKKXjbycIdwrFHXbSxStO',true,false,NULL,NULL,NULL,false,'',NULL,NULL,'',3,uuid_generate_v4(),2,now(),NULL,NULL,NULL,NULL,NULL,NULL,false,null
where not exists (select 1 from "configuration".global_configuration where key ='API_KEY_SECRET' and  tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon'));
	 


API KEY :


{
  "apis": [
    {
      "name": "Check Loan Eligibility",
      "description": "Checks whether the client is eligible to apply for a loan based on their MSISDN and other criteria.",
      "url": "/api/external/v1/loan/check-eligibility",
      "serviceCode": "",
      "HttpMethodTag": "POST"
    },
    {
      "name": "Apply for Loan",
      "description": "Submits a loan application request on behalf of a client after eligibility is confirmed.",
      "url": "/api/external/v1/loan/apply-for-loan",
      "serviceCode": "",
      "HttpMethodTag": "POST"
    },
    {
      "name": "Repay Loan Principal",
      "description": "Processes a principal repayment for an active loan using the provided payment information.",
      "url": "/api/external/v1/loan/repay-principal",
      "serviceCode": "",
      "HttpMethodTag": "POST"
    },
    {
      "name": "Close Loan",
      "description": "Closes all active accounts associated with a client once the loan is fully repaid.",
      "url": "/api/external/v1/loan/close",
      "serviceCode": "",
      "HttpMethodTag": "POST"
    },
    {
      "name": "Charge Loan Penalty",
      "description": "Applies a penalty charge to the loan due to delayed or missed payments.",
      "url": "/api/external/v1/loan/charge-penalty",
      "serviceCode": "",
      "HttpMethodTag": "POST"
    },
    {
      "name": "Initiate Litigation Process",
      "description": "Starts the litigation process for loans that are in serious default or dispute.",
      "url": "/api/external/v1/loan/initiate-litigation",
      "serviceCode": "",
      "HttpMethodTag": "POST"
    }
  ]
}















