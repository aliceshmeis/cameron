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
select uuid_generate_v4(),true,false,now(),1,'ASSET',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='ASSET');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'LIABILITY',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='LIABILITY');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'INCOME',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='INCOME');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'EXPENSE',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='EXPENSE');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'CONTROL',NULL,NULL,NULL,null 
where not exists (select 1 from billing.account_category where tag	='CONTROL');

INSERT INTO billing.account_category 
(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'EQUITY',NULL,NULL,NULL,null 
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
select uuid_generate_v4(),true,false,now(),1,'CASH',NULL,NULL,NULL,true,(select id from billing.account_category where tag	= 'ASSET')
where not exists (select 1 from billing.account_type where tag = 'CASH');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'FEE_INCOME',NULL,NULL,NULL,true,(select id from billing.account_category where tag	= 'INCOME')
where not exists (select 1 from billing.account_type where tag = 'FEE_INCOME');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'INTEREST_INCOME',NULL,NULL,NULL,true,(select id from billing.account_category where tag	= 'INCOME')
where not exists (select 1 from billing.account_type where tag = 'INTEREST_INCOME');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'PENALTY_INCOME',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'INCOME')
where not exists (select 1 from billing.account_type where tag = 'PENALTY_INCOME');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'WRITE_OFF_EXPENSE',NULL,NULL,NULL,true,(select id from billing.account_category where tag = 'EXPENSE')
where not exists (select 1 from billing.account_type where tag = 'WRITE_OFF_EXPENSE');

INSERT INTO billing.account_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,is_system,account_category_id)
select uuid_generate_v4(),true,false,now(),1,'SUSPENSE',NULL,NULL,NULL,true,(select id from billing.account_category where tag	= 'CONTROL')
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


----------------------------------------------------------------------------------Item Type LOAN-----------------------------------------------------------
INSERT INTO "catalog".item_type (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id)
select uuid_generate_v4(),true,false,now(),1,'LOAN',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)
where not exists (select 1 from "catalog".item_type where tag = 'LOAN' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
----------------------------------------------------------------------------------Item Category-----------------------------------------------------------
INSERT INTO "catalog".item_category (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,allow_multiple_subscription,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'GENERAL',NULL,NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)
where not exists (select 1 from "catalog".item_category where tag = 'GENERAL' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
----------------------------------------------------------------------------------Fee Types-----------------------------------------------------------
INSERT INTO billing.fee_type(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'ONE_TIME',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)
where not exists (select 1 from billing.fee_type where tag ='ONE_TIME' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));

INSERT INTO billing.fee_type_detail (fee_type_id,language_id,"name",description,created_date,created_by) 
select (select id from billing.fee_type where tag = 'ONE_TIME' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)),
1,'Loan One Time Fee','Loan One Time Fee',now(),1
where not exists (select 1 from billing.fee_type_detail where name = 'Loan One Time Fee' and description = 'Loan One Time Fee');

INSERT INTO billing.fee_type(record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id) 
select uuid_generate_v4(),true,false,now(),1,'PENALTY',NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)
where not exists (select 1 from billing.fee_type where tag ='PENALTY' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));

INSERT INTO billing.fee_type_detail (fee_type_id,language_id,"name",description,created_date,created_by) 
select (select id from billing.fee_type where tag = 'PENALTY' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false)),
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
 
 

INSERT INTO "configuration".criteria_type (id, "name",description,created_by,is_active,is_deleted,tag,record_guid,created_date,parent_id,last_update_date,last_update_by,is_editable) VALUES
	 (1,'login',NULL,1,true,false,'LOGIN',uuid_generate_v4(),now(),NULL,NULL,NULL,true),
	 (2,'user',NULL,1,true,false,'USER',uuid_generate_v4(),now(),NULL,NULL,NULL,true),
	 (3,'transaction',NULL,1,true,false,'TRANSACTION',uuid_generate_v4(),now(),NULL,NULL,NULL,true),
	 (4,'operation access rules',NULL,1,true,false,'OPERATION_ACCESS_RULES',uuid_generate_v4(),now(),NULL,NULL,NULL,false);
	
 
INSERT INTO "configuration".criteria_category (id,"name",created_by,criteria_type_id,is_active,is_deleted,is_editable,record_guid,created_date,tag,parent_id,last_update_date,last_update_by,"limit",description) VALUES
	 (101,'transaction payment service',1,(select id from "configuration".criteria_type where tag ='TRANSACTION'),true,false,false,'16196f44-7578-4f18-96e2-d8cac36850a9','2024-02-05 15:48:10.079','TRANSACTION_PAYMENT_SERVICE',NULL,NULL,NULL,NULL,NULL),
	 (201,'User type',1,(select id from "configuration".criteria_type where tag ='USER'),true,false,false,'00c02cf7-2116-4726-902b-8da177ef0370','2023-06-26 10:35:26.096','USER_TYPE',NULL,NULL,NULL,NULL,NULL),
	 (301,'login type',1,(select id from "configuration".criteria_type where tag ='LOGIN'),true,false,false,'7c626015-d67d-4c8c-9758-c40a3ee5dd62','2023-09-13 00:00:00.000','LOGIN_TYPE',NULL,NULL,NULL,NULL,NULL),
	 (401,'Fee Pricing Model Type',1,(select id from "configuration".criteria_type where tag ='OPERATION_ACCESS_RULES'),true,false,false,'27e8d448-984b-4f65-a15a-87b496d80377','2025-02-04 12:52:36.791','FEE_PRICING_MODEL_TYPE',NULL,NULL,NULL,NULL,NULL);

	
insert into "configuration".criteria 
(id,criteria_category_id, "name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 2115003001,
(select id from "configuration".criteria_category cc  where tag = 'FEE_PRICING_MODEL_TYPE'), 'Fixed Price',true,false,false,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false),uuid_generate_v4(),1,now(),'FIXED_PRICE',NULL,null,null,true,null,null
where not exists (select 1 from "configuration".criteria where tag ='FIXED_PRICE' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
  
----------------------------------------------------------------------------------MTN-Cameroon Tenant-----------------------------------------------------------
insert into "configuration".tenant 
(created_by,tenant_key,record_guid,is_active,is_deleted,created_date,tag,parent_id,last_update_date,last_update_by,allowed_clusters,is_pulsar) 
select 1,'mtn_cameroon',uuid_generate_v4(),true,false,now(),null,null,null,null,'standalone',false
where not exists (select 1 from "configuration".tenant where tenant_key = 'mtn_cameroon');

INSERT INTO configuration.global_configuration ("key",value,is_active,is_deleted,max_value,min_value,length,is_null,grouped,group_order,key_order,"name",tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,type_id,category_id,is_template,service_id)
select  'Identity_Service', '{  "Authority": "https://keycloak-rke-qa.montylocal.net/realms/mtn_cameroon",  "BaseUrl": "https://keycloak-rke-qa.montylocal.net",  "Clients": [   {      "ClientId": "backend-services",      "ClientGuid": "4e403a2c-84bb-45df-ba7c-9d877e9d05a4",      "DefaultRoles": [        "offline_access",        "uma_authorization",        "default-roles-mtn_cameroon"      ],            "ClientSecret": "pJFz8the8hiaTzJSz3r2X9sAEkH8kT3u"   }  ],  "TokenEndpoint": "https://keycloak-rke-qa.montylocal.net/realms/mtn_cameroon/protocol/openid-connect/token",  "Realm": "mtn_cameroon",  "Enabled": true,  "keys":[{"kid":"XLCaprE_6lTFXdkYXkXgPfqk45Nx-BYLzq9pbJwmniM","kty":"RSA","alg":"RS256","use":"sig","n":"57FzD5syisY0CU4yX41GrO50082apj5RGYUu0abXaDKQAzHudKBZOpxMlzTybwSTqiNdk1FDowTK_7cxxhhCjh8n9HZe4uvcPkMTRdEYeZ4ygPEqCxfg4ga-1HujA9ULdeyPBC0Q5DcJhx_PDDTgDVmQXPYDnotBKooYkAGQD_1SDAs4Iymu0mUrQi8ldDZ5La9VwZxpRQUjz0pKPzJgblDywToiLrlG5Wo0XF8vSpT9A9cMMdjcwRI_TfDAn3_gFH8TcCExYWs-sHvhlXJ7kyoD3ctYiLoSY0gyhcxYmareznDRE6Nx378FJA7BlKeQXsT1o5cwEh2x2UXue5Qnqw","e":"AQAB","x5c":["MIICpzCCAY8CBgGWpeMVWTANBgkqhkiG9w0BAQsFADAXMRUwEwYDVQQDDAxNVE5fQ0FNRVJPT04wHhcNMjUwNTA2MTM1NTQ0WhcNMzUwNTA2MTM1NzI0WjAXMRUwEwYDVQQDDAxNVE5fQ0FNRVJPT04wggEiMA0GCSqGSIb3DQEBAQUAA4IBDwAwggEKAoIBAQDnsXMPmzKKxjQJTjJfjUas7nTTzZqmPlEZhS7RptdoMpADMe50oFk6nEyXNPJvBJOqI12TUUOjBMr/tzHGGEKOHyf0dl7i69w+QxNF0Rh5njKA8SoLF+DiBr7Ue6MD1Qt17I8ELRDkNwmHH88MNOANWZBc9gOei0EqihiQAZAP/VIMCzgjKa7SZStCLyV0Nnktr1XBnGlFBSPPSko/MmBuUPLBOiIuuUblajRcXy9KlP0D1wwx2NzBEj9N8MCff+AUfxNwITFhaz6we+GVcnuTKgPdy1iIuhJjSDKFzFiZqt7OcNETo3HfvwUkDsGUp5BexPWjlzASHbHZRe57lCerAgMBAAEwDQYJKoZIhvcNAQELBQADggEBAKjlIM0ZXwRxy8hBH/moXDcuVxqnUKBGHrh88jDicWrt/JBvbB3aER2ZVJVHko33fA3Kq3aXLi5FHMJI9pjyGIszxt6Q0wiHYuAQ66vXcZnJxzjzhmJz13qT0gbUsxOK48Fp6T/uTUE5o8kLzjboqBmjw3to9sm+MiH0Yei0vKm7ORCvreYk+jYqHYSU9qfOdrmHZeiu8ejBwKPR2yY73GHLWTTWVIiCVb5ofLAg6uy2J6KpiPI3HMNoUM3ps2dOVKZiWafRNNUnNFo434vpl7TGK1KmHWmX3muF/jkQHfDDT6t44Mc62kAwjDWBCmQ91a5esCDetvV2eMRGkUHcqas="],"x5t":"Zo7xlyWSzf1hfswvtyo52Mt8bRA","x5t#S256":"J2cmWhhwDLD2mbGK2JGj-etpd1ZRgVQXQLfUc_MHGsE"},{"kid":"2IUFOfg5DbfV8gmpUi7rfll1WSxusVvkwiCvDbE_FCQ","kty":"RSA","alg":"RSA-OAEP","use":"enc","n":"rj_6MQwYPcjrpNase-ZmUnKZpi7Kr-mcjXmGiUqOkJgfFx7YkWc1iDioqVYLzzfkt_LTN5G-MIH5AJUkOV7w5N2xcFRcFeL3lTcjUR1LSnxjmD6hMwu2GxJheow5aWKiW_Q2hVC-IKrVBLkecOQ9Sx9lFaIXJWRYcx7kWyMueklmlXZPofLFI1z14HPw2HrzD3gw0w0gvC_qe5dOpOiu5_om_MaSsaSWipuNobK-Vba-bKvedUJYSLSmnNeOXP1l7D4BmZ8BME2Z-d1pFfsa1KcTFER1qExbLySJ2qJ2pYy-c7Lvvq8RswFO9KZ1JCvKkhw2bvup1_ydLDOOFR256w","e":"AQAB","x5c":["MIICpzCCAY8CBgGWpeMWWDANBgkqhkiG9w0BAQsFADAXMRUwEwYDVQQDDAxNVE5fQ0FNRVJPT04wHhcNMjUwNTA2MTM1NTQ1WhcNMzUwNTA2MTM1NzI1WjAXMRUwEwYDVQQDDAxNVE5fQ0FNRVJPT04wggEiMA0GCSqGSIb3DQEBAQUAA4IBDwAwggEKAoIBAQCuP/oxDBg9yOuk1qx75mZScpmmLsqv6ZyNeYaJSo6QmB8XHtiRZzWIOKipVgvPN+S38tM3kb4wgfkAlSQ5XvDk3bFwVFwV4veVNyNRHUtKfGOYPqEzC7YbEmF6jDlpYqJb9DaFUL4gqtUEuR5w5D1LH2UVohclZFhzHuRbIy56SWaVdk+h8sUjXPXgc/DYevMPeDDTDSC8L+p7l06k6K7n+ib8xpKxpJaKm42hsr5Vtr5sq951QlhItKac145c/WXsPgGZnwEwTZn53WkV+xrUpxMURHWoTFsvJInaonaljL5zsu++rxGzAU70pnUkK8qSHDZu+6nX/J0sM44VHbnrAgMBAAEwDQYJKoZIhvcNAQELBQADggEBABPfjc+e+D1b5DXOvaI1S/XWfa+H0mA1AnKbr0B+Res5M712qaEoq8kQk+Cg44nfW2811GS5auUDZzYSRQVPbUFXJNr+KX1KvytvD98WDZ8/eXlzwiOnvo+JxITVflOX7hSbdFGJ25SXv7URQjPne+/3V43sid0XPviuq5X/IrB0yIsInhhlDXaZuVt61n+F4R+0Zea/MFl3N+xP86FO24GodXmceqiP5ul2DIVjSu9/nMThDIGAmsCFaI2XXFiBAb8jNxUFmSObcTacQVSnqzjb2AYqCaeqFej9yALlL50RUzunziYswzBwWD041nq8npKjX8Dh6DrG0F/3Oxwe2Og="],"x5t":"4hlZ0LuocfDJybpbVPPlBixkW1E","x5t#S256":"veZr-M7aX9b4RpAe2cN71IqLHnWJ0DuZLKXSU6HSqaE"}]}',
	true,false,NULL,NULL,NULL,false,NULL,NULL,NULL,NULL,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon'),
	uuid_generate_v4(),1,now(),NULL,NULL,NULL,NULL,NULL,NULL,false,null 
	where not exists (select 1 from "configuration".global_configuration gc where key = 'Identity_Service' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon'));

INSERT INTO "member"."user" (record_guid,is_active,is_deleted,created_date,created_by,tag,parent_id,last_update_date,last_update_by,tenant_id,client_id,provider_id,user_type_id,profile_url,profile_id,user_category_id,activation_email_last_sent,agent_id,subscription_correlation_id)
select 'c015595b-ef57-4cb4-bb03-834d9114d45a',true,false,now(),1,NULL,NULL,NULL,NULL,(tenant),NULL,NULL,
(select id from "configuration".criteria c where tag = 'AGENT' and tenant_id =(select id from "configuration".tenant where tenant_key = 'mtn_cameroon')),NULL,NULL,NULL,NULL,NULL,null
where not exists (select 1 from "member"."user"  where record_guid = 'c015595b-ef57-4cb4-bb03-834d9114d45a');

 
insert into "configuration".criteria 
(id,criteria_category_id, "name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 2411601001,
(select id from "configuration".criteria_category cc  where tag = 'USER_TYPE'), 'Agent',true,false,false,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false),uuid_generate_v4(),1,now(),'AGENT',NULL,null,null,true,null,null
where not exists (select 1 from "configuration".criteria where tag ='AGENT' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
   
insert into "configuration".criteria 
(id,criteria_category_id, "name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 2410605001,
(select id from "configuration".criteria_category cc  where tag = 'TRANSACTION_PAYMENT_SERVICE'), 'Online',true,false,false,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false),uuid_generate_v4(),1,now(),'ONLINE',NULL,null,null,true,null,null
where not exists (select 1 from "configuration".criteria where tag ='ONLINE' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
  

insert into "configuration".criteria 
(id,criteria_category_id, "name",is_active,is_deleted,is_editable,tenant_id,record_guid,created_by,created_date,tag,parent_id,last_update_date,last_update_by,is_update_tracker,update_tracker_id,description) 
select 2410605001,
(select id from "configuration".criteria_category cc  where tag = 'LOGIN_TYPE'), 'Client',true,false,false,(select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false),uuid_generate_v4(),1,now(),'CLIENT',NULL,null,null,true,null,null
where not exists (select 1 from "configuration".criteria where tag ='CLIENT' and tenant_id = (select id from "configuration".tenant where tenant_key = 'mtn_cameroon' and is_active=true and is_deleted=false));
   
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
'fdd3f1ae-bfa4-41ce-a72b-acbbc749d319',true,false,now(),1,NULL,NULL,null,null,NULL,NULL,(select id from "member"."user" where record_guid = 'c015595b-ef57-4cb4-bb03-834d9114d45a'),
'96171162091','96171162091','ismail.hajali@montymobile.com',true,NULL,'Ismail','Haj Ali',NULL,'ismail.hajali@montymobile.com','ismail.hajali@montymobile.com',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,null
where not exists (select 1 from "member".contact c where record_guid = 'fdd3f1ae-bfa4-41ce-a72b-acbbc749d319');


	